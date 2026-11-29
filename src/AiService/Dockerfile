# syntax=docker/dockerfile:1
FROM scratch AS minilm
ARG MINILM_REVISION=1110a243fdf4706b3f48f1d95db1a4f5529b4d41
ADD --checksum=sha256:6fd5d72fe4589f189f8ebc006442dbb529bb7ce38f8082112682524616046452 https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/resolve/${MINILM_REVISION}/onnx/model.onnx /model.onnx
ADD --checksum=sha256:be50c3628f2bf5bb5e3a7f17b1f74611b2561a3a27eeab05e5aa30f411572037 https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/resolve/${MINILM_REVISION}/tokenizer.json /tokenizer.json

FROM python:3.12-slim
WORKDIR /app
COPY src/AiService/requirements*.txt ./
RUN pip install --no-cache-dir -r requirements.txt

RUN install -d -m 0755 /app/minilm && cp /usr/share/common-licenses/Apache-2.0 /app/minilm/LICENSE && useradd --create-home ai
COPY --from=minilm --chmod=0444 /model.onnx /tokenizer.json /app/minilm/

COPY src/AiService/app ./app
USER ai
ENV PYTHONUNBUFFERED=1 AI_ENABLE_DRILL_RANKER=true TOKENIZERS_PARALLELISM=false
RUN --network=none --mount=type=bind,source=src/AiService/smoke_minilm.py,target=/tmp/smoke_minilm.py \
    AI_SERVICE_KEY=minilm-build-smoke-key-for-local-use PYTHONPATH=/app python /tmp/smoke_minilm.py
EXPOSE 8000
HEALTHCHECK --interval=15s --timeout=3s CMD python -c "import urllib.request; urllib.request.urlopen('http://localhost:8000/ready')"
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000", "--workers", "1"]
