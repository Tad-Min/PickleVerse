// Mục đích tệp: phòng lưới trắng quanh vợt khi xem chi tiết trong Cửa hàng và Bộ sưu tập.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.Shop
{
    /// <summary>
    /// The white grid room around the inspected paddle (every skin): floor and four walls with dark square lines, lit softly from above,
    /// the corner behind the paddle on the left. Built in code under the preview studio on layer 30, so it costs no texture or scene data.
    /// Distances are in metres of the real paddle; the room object is scaled like the preview prefabs (0.412 m paddle shown 2 units tall).
    /// A skin reveal may dim the studio, light the room with fire and run a glowing wave over the lines.
    /// </summary>
    public sealed class PaddlePreviewRoom : MonoBehaviour
    {
        public const int Layer = 30;
        public const float PaddleScale = 4.8567266f, FloorBelowCentre = .506f, HalfSize = 2.1f, Height = 2.8f;
        public const int FireLights = 4;
        /// <summary>Direction from the paddle to the default detail camera: a 3/4 view from the right, slightly above, showing the corner.</summary>
        public static readonly Vector3 ViewDirection = new Vector3(.3567f, .0446f, -.9330f).normalized;
        static readonly int RoomLightId = Shader.PropertyToID("_RoomLight"), WaveId = Shader.PropertyToID("_Wave"),
            FirePositionId = Shader.PropertyToID("_FirePosition"), FireColorId = Shader.PropertyToID("_FireColor"), FillId = Shader.PropertyToID("_Fill"),
            HeatId = Shader.PropertyToID("_Heat"), RingCentreId = Shader.PropertyToID("_RingCentre");
        static readonly Color DefaultHeat = new Color(1, .30f, .05f);
        readonly Vector4[] firePosition = new Vector4[FireLights], fireColor = new Vector4[FireLights];
        Material material;
        Light[] studioLights;
        float[] studioIntensity;
        SphericalHarmonicsL2 ambient;
        float reflection;
        bool dimmed;

        /// <summary>The room under the studio, created on first use.</summary>
        public static PaddlePreviewRoom Ensure(Transform studio)
        {
            var room = studio.GetComponentInChildren<PaddlePreviewRoom>(true);
            if (room)
                return room;
            var go = new GameObject("Grid Room") { layer = Layer };
            go.transform.SetParent(studio, false);
            go.transform.localPosition = new Vector3(0, -FloorBelowCentre * PaddleScale, 0);
            go.transform.localScale = Vector3.one * PaddleScale;
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            room = go.AddComponent<PaddlePreviewRoom>();
            var source = Resources.Load<Material>("Shop/GridRoom");
            if (source)
                renderer.sharedMaterial = room.material = new Material(source) { name = "Grid Room (instance)" };
            else
                Debug.LogError("Shop/GridRoom material is missing.");
            room.studioLights = studio.GetComponentsInChildren<Light>(true);
            room.studioIntensity = new float[room.studioLights.Length];
            for (int i = 0; i < room.studioLights.Length; i++)
                room.studioIntensity[i] = room.studioLights[i].intensity;
            room.ResetLighting();
            return room;
        }

        /// <summary>Default detail camera pose relative to the studio, at the given distance from the paddle.</summary>
        public static void CameraPose(float distance, out Vector3 position, out Quaternion rotation)
        {
            position = ViewDirection * distance;
            rotation = Quaternion.LookRotation(-ViewDirection, Vector3.up);
        }

        /// <summary>Studio light, ambient and room brightness: 1 = normal, near 0 = dark stage (the key keeps a quarter, as a spotlight).</summary>
        public void SetLighting(float room)
        {
            if (!dimmed)
            {
                ambient = RenderSettings.ambientProbe;
                reflection = RenderSettings.reflectionIntensity;
                dimmed = true;
            }
            for (int i = 0; i < studioLights.Length; i++)
                if (studioLights[i])
                    studioLights[i].intensity = studioIntensity[i] * (studioLights[i].type == LightType.Directional ? .25f + .75f * room : .35f + .65f * room);
            RenderSettings.ambientProbe = ambient * Mathf.Lerp(.06f, 1, room);
            RenderSettings.reflectionIntensity = reflection * Mathf.Lerp(.2f, 1, room);
            if (material)
                material.SetFloat(RoomLightId, room);
        }

        /// <summary>Glowing lines: x wave front distance (m along the floor then up the walls), y wave strength, z fire ring radius (m), w its glow.</summary>
        public void SetWave(Vector4 wave)
        {
            if (material)
                material.SetVector(WaveId, wave);
        }

        /// <summary>Fire light on the room: position in room metres (floor centre = origin, y up) and colour times power (W).</summary>
        public void SetFire(int index, Vector3 position, Color color, float watts)
        {
            if (index < 0 || index >= FireLights)
                return;
            firePosition[index] = position;
            fireColor[index] = new Vector4(color.r, color.g, color.b, 0) * watts;
            if (material)
            {
                material.SetVectorArray(FirePositionId, firePosition);
                material.SetVectorArray(FireColorId, fireColor);
            }
        }

        /// <summary>Warm light bounced around the room by the fire (linear colour, added to the room's light).</summary>
        public void SetFill(Color fill)
        {
            if (material)
                material.SetColor(FillId, fill);
        }

        /// <summary>Colour of the glowing lines and where the fire ring on the floor is centred (room metres, x and z).</summary>
        public void SetFireLook(Color heat, Vector2 ringCentre)
        {
            if (!material)
                return;
            material.SetColor(HeatId, heat);
            material.SetVector(RingCentreId, ringCentre);
        }

        /// <summary>Back to the plain white room.</summary>
        public void ResetLighting()
        {
            if (dimmed)
            {
                RenderSettings.ambientProbe = ambient;
                RenderSettings.reflectionIntensity = reflection;
                dimmed = false;
            }
            if (studioLights != null)
                for (int i = 0; i < studioLights.Length; i++)
                    if (studioLights[i])
                        studioLights[i].intensity = studioIntensity[i];
            System.Array.Clear(firePosition, 0, FireLights);
            System.Array.Clear(fireColor, 0, FireLights);
            if (!material)
                return;
            material.SetFloat(RoomLightId, 1);
            material.SetColor(FillId, Color.black);
            material.SetColor(HeatId, DefaultHeat);
            material.SetVector(RingCentreId, Vector4.zero);
            material.SetVector(WaveId, new Vector4(-1, 0, 0, 0));
            material.SetVectorArray(FirePositionId, firePosition);
            material.SetVectorArray(FireColorId, fireColor);
        }

        void OnDestroy()
        {
            if (dimmed)
                ResetLighting();
            if (!material)
                return;
            if (Application.isPlaying)
                Destroy(material);
            else
                DestroyImmediate(material);
        }

        /// <summary>Floor and four walls facing inwards (open top), in room metres.</summary>
        public static Mesh BuildMesh()
        {
            float h = HalfSize, t = Height;
            var v = new[]
            {
                new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h),      // floor, normal +y
                new Vector3(-h, 0, h), new Vector3(-h, t, h), new Vector3(h, t, h), new Vector3(h, 0, h),        // far wall, normal -z
                new Vector3(-h, 0, -h), new Vector3(-h, t, -h), new Vector3(-h, t, h), new Vector3(-h, 0, h),    // left wall, normal +x
                new Vector3(h, 0, h), new Vector3(h, t, h), new Vector3(h, t, -h), new Vector3(h, 0, -h),        // right wall, normal -x
                new Vector3(h, 0, -h), new Vector3(h, t, -h), new Vector3(-h, t, -h), new Vector3(-h, 0, -h),    // near wall, normal +z
            };
            var n = new Vector3[v.Length];
            var normals = new[] { Vector3.up, Vector3.back, Vector3.right, Vector3.left, Vector3.forward };
            var tris = new int[30];
            for (int f = 0; f < 5; f++)
            {
                for (int k = 0; k < 4; k++)
                    n[f * 4 + k] = normals[f];
                int b = f * 4;
                tris[f * 6] = b;
                tris[f * 6 + 1] = b + 1;
                tris[f * 6 + 2] = b + 2;
                tris[f * 6 + 3] = b;
                tris[f * 6 + 4] = b + 2;
                tris[f * 6 + 5] = b + 3;
            }
            var mesh = new Mesh { name = "Grid Room", vertices = v, normals = n, triangles = tris };
            mesh.bounds = new Bounds(new Vector3(0, t / 2, 0), new Vector3(2 * h, t, 2 * h));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
