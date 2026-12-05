import logging
from pathlib import Path
from threading import Lock

import numpy as np


logger = logging.getLogger(__name__)

# English descriptions of the published drills that have alternatives for the same technique.
DRILL_PROFILES = {
    "serve": ("Serve", "Basic pickleball serve. Time ball contact and get a legal serve into the opposite service court."),
    "serve-alternating": ("Serve", "Serve from alternating sides. Aim into the marked diagonal targets and keep both feet behind the baseline."),
    "dink": ("Dink", "Basic dink after the bounce. Use a soft stroke and a low arc to control the ball into the kitchen."),
    "dink-cross": ("Dink", "Crosscourt dink. Hold the diagonal shot input and land the ball in the marked opposite kitchen target."),
    "volley": ("Volley", "Basic volley. Time contact before the bounce and hit cleanly while standing outside the kitchen."),
    "volley-recovery": ("Volley", "Volley and recover. Stop forward momentum and return to the ready position after hitting the ball."),
}
ISSUES = {
    "Early": "making contact too early",
    "Late": "making contact too late",
    "LateServe": "making contact too late on the serve",
    "Kitchen": "volleying while standing inside the kitchen",
    "Momentum": "forward momentum carrying the player into the kitchen after a volley",
    "Net": "hitting the ball into the net",
    "Out": "hitting the ball out of bounds",
    "Target": "missing the marked aiming target",
    "Movement": "failing to recover to the ready position after the shot",
    "DinkTooHigh": "sending the dink over the net with too high an arc",
    "ServeFeet": "standing in the wrong position at contact on the serve",
    "WrongInput": "using the wrong shot controls",
    "Spacing": "leaving too much space between partners",
    "Miss": "missing contact with the ball",
    "DoubleBounce": "allowing the ball to bounce twice before returning it",
}


class MiniLmDrillRanker:
    def __init__(self, model_dir, enabled):
        self.status = "disabled"
        self._inference_slot = Lock()
        if not enabled:
            return

        self.status = "unavailable"
        try:
            import onnxruntime as ort
            from tokenizers import Tokenizer

            model_dir = Path(model_dir)
            options = ort.SessionOptions()
            options.intra_op_num_threads = 1
            options.inter_op_num_threads = 1
            options.add_session_config_entry("session.intra_op.allow_spinning", "0")
            self._session = ort.InferenceSession(str(model_dir / "model.onnx"), options, providers=["CPUExecutionProvider"])
            self._input_names = [entry.name for entry in self._session.get_inputs()]
            self._tokenizer = Tokenizer.from_file(str(model_dir / "tokenizer.json"))
            self._tokenizer.enable_truncation(max_length=128)
            self._tokenizer.enable_padding()
            # Tính sẵn vector cho mô tả các bài tập. Mỗi lượt phân tích chỉ cần mã hóa câu mô tả lỗi.
            embeddings = self._encode([description for _, description in DRILL_PROFILES.values()])
            self._profiles = dict(zip(DRILL_PROFILES, embeddings, strict=True))
        except Exception:
            logger.exception("MiniLM drill ranker could not load its checkpoint")
            return
        self.status = "enabled"

    def _encode(self, texts):
        tokens = self._tokenizer.encode_batch(texts)
        inputs = {
            "input_ids": np.asarray([row.ids for row in tokens], dtype=np.int64),
            "attention_mask": np.asarray([row.attention_mask for row in tokens], dtype=np.int64),
            "token_type_ids": np.asarray([row.type_ids for row in tokens], dtype=np.int64),
        }
        hidden_states = self._session.run(None, {name: inputs[name] for name in self._input_names})[0]
        # Lấy trung bình vector của các token thật, bỏ token đệm, rồi chuẩn hóa độ dài về 1.
        mask = inputs["attention_mask"][..., None].astype(hidden_states.dtype)
        pooled = (hidden_states * mask).sum(axis=1) / mask.sum(axis=1)
        norms = np.linalg.norm(pooled, axis=1, keepdims=True)
        if not np.isfinite(norms).all() or np.any(norms <= 0):
            raise ValueError("MiniLM returned an invalid embedding")
        return pooled / norms

    def rank(self, technique, code, errors, opportunities, candidates):
        """Return a candidate ordering, or None when none of the supplied drills can be compared."""
        if self.status != "enabled" or code not in ISSUES:
            return None
        matching = [(index, drill) for index, drill in enumerate(candidates)
                    if drill.id in self._profiles and DRILL_PROFILES[drill.id][0] == technique]
        if len(matching) < 2:
            return None
        # Chỉ chạy một lượt suy luận cùng lúc. Khi mô hình đang bận, giữ thứ tự từ bộ luật.
        if not self._inference_slot.acquire(blocking=False):
            return candidates
        try:
            query = f"Pickleball {technique.lower()} practice to correct {ISSUES[code]}. Observed in {errors} of {opportunities} attempts."
            vector = self._encode([query])[0]
            # Với vector đã chuẩn hóa, tích vô hướng là độ tương đồng cosine. Điểm cao hơn xếp trước.
            ranked = sorted((drill for _, drill in matching), key=lambda drill: -(self._profiles[drill.id] @ vector))
            result = list(candidates)
            # Chỉ đổi chỗ các bài có vector, giữ vị trí của những bài còn lại.
            for (index, _), drill in zip(matching, ranked, strict=True):
                result[index] = drill
            return result
        except Exception:
            self.status = "unavailable"
            logger.exception("MiniLM drill ranking failed; using the rules for subsequent requests")
            return candidates
        finally:
            self._inference_slot.release()
