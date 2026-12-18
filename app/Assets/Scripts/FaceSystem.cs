using System;
using System.IO;
using UnityEngine;

namespace MugshotMayhem
{
    public enum FaceExpression
    {
        Normal,
        Angry,
        Hurt,
        Dizzy,
        Victory
    }

    [System.Serializable]
    public class FaceData
    {
        public float scale = 1.0f;
        public float rotation = 0.0f;
        public float offsetX = 0.0f;
        public float offsetY = 0.0f;
        public float brightness = 1.0f;
        public bool isCustom = false;
        public string characterName = "Hero";
    }

    public class FaceSystem : MonoBehaviour
    {
        public static FaceSystem Instance { get; private set; }

        public const string SAFETY_NOTICE = "Only use photos you have permission to use. Keep it fun, not harassing.";

        [Header("Runtime Face Textures")]
        public Texture2D playerBaseFace;
        public Texture2D rivalBaseFace;
        public Texture2D playerSourcePhoto;
        public Texture2D rivalSourcePhoto;
        public Texture2D currentWorkingPhoto;
        public int currentSampleIndex = 0;

        [Header("Face Configurations")]
        public FaceData playerConfig = new FaceData { characterName = "Hero" };
        public FaceData rivalConfig = new FaceData { characterName = "The Rival" };

        private string faceDirectory;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializePaths();
                LoadSavedFaces();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializePaths()
        {
            faceDirectory = Path.Combine(Application.persistentDataPath, "MugshotFaces");
            if (!Directory.Exists(faceDirectory))
            {
                Directory.CreateDirectory(faceDirectory);
            }

            try
            {
                string sampleDir = Path.Combine(faceDirectory, "Samples");
                if (!Directory.Exists(sampleDir))
                {
                    Directory.CreateDirectory(sampleDir);
                }

                string heroSample = Path.Combine(sampleDir, "Sample_Hero.png");
                string rivalSample = Path.Combine(sampleDir, "Sample_Rival.png");
                string bossSample = Path.Combine(sampleDir, "Sample_Boss.png");
                if (!File.Exists(heroSample))
                {
                    Texture2D t0 = GenerateProceduralCaricature(0, new Color(0.98f, 0.82f, 0.68f), "Hero");
                    File.WriteAllBytes(heroSample, t0.EncodeToPNG());
                }
                if (!File.Exists(rivalSample))
                {
                    Texture2D t1 = GenerateProceduralCaricature(1, new Color(0.90f, 0.74f, 0.62f), "Rival");
                    File.WriteAllBytes(rivalSample, t1.EncodeToPNG());
                }
                if (!File.Exists(bossSample))
                {
                    Texture2D t2 = GenerateProceduralCaricature(3, new Color(0.82f, 0.65f, 0.50f), "Boss");
                    File.WriteAllBytes(bossSample, t2.EncodeToPNG());
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FaceSystem] Sample export error: " + ex.Message);
            }
        }

        public void LoadSavedFaces()
        {
            string playerImgPath = Path.Combine(faceDirectory, "player_face.png");
            string playerSrcPath = Path.Combine(faceDirectory, "player_source.png");
            string playerJsonPath = Path.Combine(faceDirectory, "player_config.json");

            if (File.Exists(playerImgPath))
            {
                byte[] data = File.ReadAllBytes(playerImgPath);
                Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                tex.LoadImage(data);
                playerBaseFace = tex;
                if (File.Exists(playerJsonPath))
                {
                    playerConfig = JsonUtility.FromJson<FaceData>(File.ReadAllText(playerJsonPath));
                }
                playerConfig.isCustom = true;
            }
            else
            {
                playerBaseFace = GenerateProceduralCaricature(0, new Color(0.98f, 0.82f, 0.68f), "Hero");
                playerConfig.isCustom = false;
            }

            if (File.Exists(playerSrcPath))
            {
                byte[] sdata = File.ReadAllBytes(playerSrcPath);
                Texture2D stex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                stex.LoadImage(sdata);
                stex.wrapMode = TextureWrapMode.Clamp;
                playerSourcePhoto = stex;
            }
            else
            {
                playerSourcePhoto = playerBaseFace;
            }

            string rivalImgPath = Path.Combine(faceDirectory, "rival_face.png");
            string rivalSrcPath = Path.Combine(faceDirectory, "rival_source.png");
            string rivalJsonPath = Path.Combine(faceDirectory, "rival_config.json");

            if (File.Exists(rivalImgPath))
            {
                byte[] data = File.ReadAllBytes(rivalImgPath);
                Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                tex.LoadImage(data);
                rivalBaseFace = tex;
                if (File.Exists(rivalJsonPath))
                {
                    rivalConfig = JsonUtility.FromJson<FaceData>(File.ReadAllText(rivalJsonPath));
                }
                rivalConfig.isCustom = true;
            }
            else
            {
                rivalBaseFace = GenerateProceduralCaricature(1, new Color(0.90f, 0.74f, 0.62f), "Rival");
                rivalConfig.isCustom = false;
            }

            if (File.Exists(rivalSrcPath))
            {
                byte[] sdata = File.ReadAllBytes(rivalSrcPath);
                Texture2D stex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                stex.LoadImage(sdata);
                stex.wrapMode = TextureWrapMode.Clamp;
                rivalSourcePhoto = stex;
            }
            else
            {
                rivalSourcePhoto = rivalBaseFace;
            }
        }

        public Texture2D LoadImageFromFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            path = path.Trim('\"', '\'', ' ');
            if (!File.Exists(path)) return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    tex.wrapMode = TextureWrapMode.Clamp;
                    return tex;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FaceSystem] Failed loading image from: " + path + " error: " + ex.Message);
            }
            return null;
        }

        public void SetWorkingPhoto(Texture2D photo)
        {
            if (photo != null)
            {
                photo.wrapMode = TextureWrapMode.Clamp;
                currentWorkingPhoto = photo;
            }
        }

        public void SetWorkingPhotoFromSample(int sampleIndex, bool forRival)
        {
            currentSampleIndex = sampleIndex;
            currentWorkingPhoto = GetSampleFace(sampleIndex, forRival);
        }

        public Texture2D GetSampleFace(int index, bool forRival)
        {
            int style = Mathf.Abs(index) % 6;
            switch (style)
            {
                case 0:
                    return GenerateProceduralCaricature(forRival ? 1 : 0, forRival ? new Color(0.90f, 0.74f, 0.62f) : new Color(0.98f, 0.82f, 0.68f), forRival ? "Rival" : "Hero");
                case 1:
                    return GenerateProceduralCaricature(2, new Color(1.0f, 0.88f, 0.72f), "Fall Guy Cartoon");
                case 2:
                    return GenerateProceduralCaricature(3, new Color(0.82f, 0.65f, 0.50f), "Bruiser Boxer");
                case 3:
                    return GenerateProceduralCaricature(4, new Color(0.92f, 0.80f, 0.70f), "Shadow Ninja");
                case 4:
                    return GenerateProceduralCaricature(5, new Color(1.0f, 0.85f, 0.20f), "Golden Legend");
                case 5:
                default:
                    return GenerateProceduralCaricature(0, new Color(0.85f, 0.90f, 1.0f), "Cyber Fighter");
            }
        }

        public Texture2D GetCurrentSourcePhoto(bool forRival)
        {
            if (currentWorkingPhoto != null) return currentWorkingPhoto;
            if (forRival) return rivalSourcePhoto != null ? rivalSourcePhoto : rivalBaseFace;
            return playerSourcePhoto != null ? playerSourcePhoto : playerBaseFace;
        }

        public void SavePlayerFace(Texture2D croppedTexture, FaceData data)
        {
            playerBaseFace = croppedTexture;
            playerConfig = data;
            playerConfig.isCustom = true;

            try
            {
                string imgPath = Path.Combine(faceDirectory, "player_face.png");
                string jsonPath = Path.Combine(faceDirectory, "player_config.json");
                File.WriteAllBytes(imgPath, croppedTexture.EncodeToPNG());
                File.WriteAllText(jsonPath, JsonUtility.ToJson(data, true));

                if (currentWorkingPhoto != null)
                {
                    playerSourcePhoto = currentWorkingPhoto;
                    string srcPath = Path.Combine(faceDirectory, "player_source.png");
                    File.WriteAllBytes(srcPath, currentWorkingPhoto.EncodeToPNG());
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FaceSystem] Failed to save player face: " + e.Message);
            }

            RefreshAllSceneFaces();
        }

        public void SaveRivalFace(Texture2D croppedTexture, FaceData data)
        {
            rivalBaseFace = croppedTexture;
            rivalConfig = data;
            rivalConfig.isCustom = true;

            try
            {
                string imgPath = Path.Combine(faceDirectory, "rival_face.png");
                string jsonPath = Path.Combine(faceDirectory, "rival_config.json");
                File.WriteAllBytes(imgPath, croppedTexture.EncodeToPNG());
                File.WriteAllText(jsonPath, JsonUtility.ToJson(data, true));

                if (currentWorkingPhoto != null)
                {
                    rivalSourcePhoto = currentWorkingPhoto;
                    string srcPath = Path.Combine(faceDirectory, "rival_source.png");
                    File.WriteAllBytes(srcPath, currentWorkingPhoto.EncodeToPNG());
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FaceSystem] Failed to save rival face: " + e.Message);
            }

            RefreshAllSceneFaces();
        }

        public void RemovePlayerFace()
        {
            playerBaseFace = GenerateProceduralCaricature(0, new Color(0.98f, 0.82f, 0.68f), "Hero");
            playerSourcePhoto = playerBaseFace;
            currentWorkingPhoto = playerBaseFace;
            playerConfig = new FaceData { characterName = "Hero", isCustom = false };
            string imgPath = Path.Combine(faceDirectory, "player_face.png");
            string srcPath = Path.Combine(faceDirectory, "player_source.png");
            string jsonPath = Path.Combine(faceDirectory, "player_config.json");
            if (File.Exists(imgPath)) File.Delete(imgPath);
            if (File.Exists(srcPath)) File.Delete(srcPath);
            if (File.Exists(jsonPath)) File.Delete(jsonPath);

            RefreshAllSceneFaces();
        }

        public void RemoveRivalFace()
        {
            rivalBaseFace = GenerateProceduralCaricature(1, new Color(0.90f, 0.74f, 0.62f), "Rival");
            rivalSourcePhoto = rivalBaseFace;
            currentWorkingPhoto = rivalBaseFace;
            rivalConfig = new FaceData { characterName = "The Rival", isCustom = false };
            string imgPath = Path.Combine(faceDirectory, "rival_face.png");
            string srcPath = Path.Combine(faceDirectory, "rival_source.png");
            string jsonPath = Path.Combine(faceDirectory, "rival_config.json");
            if (File.Exists(imgPath)) File.Delete(imgPath);
            if (File.Exists(srcPath)) File.Delete(srcPath);
            if (File.Exists(jsonPath)) File.Delete(jsonPath);

            RefreshAllSceneFaces();
        }

        public void RefreshAllSceneFaces()
        {
            VisualCharacter[] characters = UnityEngine.Object.FindObjectsByType<VisualCharacter>(FindObjectsInactive.Include);
            foreach (var vc in characters)
            {
                vc.UpdateFaceTexture();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdatePlayerPortrait();
                UIManager.Instance.UpdateBossPortrait();
            }
        }

        public Texture2D ApplyCircularCrop(Texture2D source, float scale, float rotation, float offX, float offY, float brightness)
        {
            if (source == null) source = Texture2D.whiteTexture;
            source.wrapMode = TextureWrapMode.Clamp;

            int size = 256;
            Texture2D output = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] outPixels = new Color[size * size];

            float rad = rotation * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxRadius = size * 0.47f;

            float aspect = (float)source.width / Mathf.Max(1, source.height);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;
                    Vector2 pos = new Vector2(x, y);
                    float dist = Vector2.Distance(pos, center);

                    if (dist > maxRadius)
                    {
                        outPixels[index] = Color.clear;
                        continue;
                    }

                    // Anti-aliasing edge
                    float alpha = 1.0f;
                    if (dist > maxRadius - 2.5f)
                    {
                        alpha = Mathf.Clamp01((maxRadius - dist) / 2.5f);
                    }

                    // Map to source UV with transformation
                    Vector2 offsetPos = pos - center;
                    // Rotate
                    Vector2 rotated = new Vector2(
                        offsetPos.x * cos - offsetPos.y * sin,
                        offsetPos.x * sin + offsetPos.y * cos
                    );
                    // Scale and offset
                    Vector2 samplePos = (rotated / Mathf.Max(0.1f, scale)) + center + new Vector2(offX * size, offY * size);
                    
                    float normX = (samplePos.x - center.x) / size;
                    float normY = (samplePos.y - center.y) / size;

                    float u, v;
                    if (aspect >= 1.0f)
                    {
                        u = 0.5f + (normX / aspect);
                        v = 0.5f + normY;
                    }
                    else
                    {
                        u = 0.5f + normX;
                        v = 0.5f + (normY * aspect);
                    }

                    Color srcColor;
                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                    {
                        srcColor = Color.clear;
                    }
                    else
                    {
                        srcColor = source.GetPixelBilinear(u, v);
                    }

                    // Apply brightness
                    srcColor.r = Mathf.Clamp01(srcColor.r * brightness);
                    srcColor.g = Mathf.Clamp01(srcColor.g * brightness);
                    srcColor.b = Mathf.Clamp01(srcColor.b * brightness);
                    srcColor.a *= alpha;

                    outPixels[index] = srcColor;
                }
            }

            output.SetPixels(outPixels);
            output.Apply();
            return output;
        }

        public Texture2D GetRenderedFace(Texture2D baseFace, FaceExpression expression)
        {
            if (baseFace == null) return Texture2D.whiteTexture;

            int size = baseFace.width;
            Texture2D composite = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = baseFace.GetPixels();

            // Apply expression warp/overlays
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int idx = y * size + x;
                    Color c = pixels[idx];
                    if (c.a <= 0.05f) continue;

                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    switch (expression)
                    {
                        case FaceExpression.Angry:
                            // Reddish flush
                            c.r = Mathf.Min(1.0f, c.r * 1.35f + 0.1f);
                            c.g *= 0.85f;
                            c.b *= 0.80f;
                            // Angry eyebrow slant (dark lines over brow area)
                            if (ny > 0.58f && ny < 0.68f)
                            {
                                float browSlant = (nx < 0.5f) ? (0.64f - (0.5f - nx) * 0.18f) : (0.64f - (nx - 0.5f) * 0.18f);
                                if (Mathf.Abs(ny - browSlant) < 0.035f && nx > 0.22f && nx < 0.78f && Mathf.Abs(nx - 0.5f) > 0.06f)
                                {
                                    c = Color.Lerp(c, new Color(0.1f, 0.05f, 0.05f, 1f), 0.9f);
                                }
                            }
                            break;

                        case FaceExpression.Hurt:
                            // Bruised tint
                            if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.35f, 0.45f)) < 0.14f)
                            {
                                c.r *= 0.7f;
                                c.g *= 0.6f;
                                c.b = Mathf.Min(1f, c.b * 1.4f + 0.2f); // purple/blue bruise
                            }
                            // Cartoon bandaid on cheek
                            if (Mathf.Abs(nx - 0.65f) < 0.09f && Mathf.Abs(ny - 0.38f) < 0.04f)
                            {
                                c = new Color(0.95f, 0.78f, 0.55f, 1f);
                            }
                            // Dizzy tear drop
                            if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.3f, 0.32f)) < 0.045f)
                            {
                                c = new Color(0.3f, 0.7f, 1.0f, 0.9f);
                            }
                            break;

                        case FaceExpression.Dizzy:
                            // Spiral cartoon eyes
                            Vector2 leftEye = new Vector2(0.36f, 0.56f);
                            Vector2 rightEye = new Vector2(0.64f, 0.56f);
                            float dL = Vector2.Distance(new Vector2(nx, ny), leftEye);
                            float dR = Vector2.Distance(new Vector2(nx, ny), rightEye);
                            if (dL < 0.10f || dR < 0.10f)
                            {
                                Vector2 center = (dL < 0.10f) ? leftEye : rightEye;
                                Vector2 diff = new Vector2(nx, ny) - center;
                                float angle = Mathf.Atan2(diff.y, diff.x);
                                float dist = diff.magnitude;
                                float spiral = Mathf.Sin(angle * 2f + dist * 50f);
                                c = (spiral > 0f) ? Color.black : new Color(1f, 0.9f, 0.2f, 1f);
                            }
                            break;

                        case FaceExpression.Victory:
                            // Golden sparkle & wide gleaming teeth
                            if (ny > 0.24f && ny < 0.36f && Mathf.Abs(nx - 0.5f) < 0.18f)
                            {
                                c = Color.white; // sparkling wide smile
                            }
                            // Golden cheek blush
                            if (Mathf.Abs(nx - 0.5f) > 0.2f && Mathf.Abs(nx - 0.5f) < 0.35f && Mathf.Abs(ny - 0.42f) < 0.07f)
                            {
                                c = Color.Lerp(c, new Color(1f, 0.4f, 0.6f, 1f), 0.5f);
                            }
                            break;
                    }

                    pixels[idx] = c;
                }
            }

            composite.SetPixels(pixels);
            composite.Apply();
            return composite;
        }

        public Texture2D GenerateProceduralCaricature(int styleIndex, Color skinColor, string label)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.44f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int idx = y * size + x;
                    Vector2 p = new Vector2(x, y);
                    float d = Vector2.Distance(p, center);

                    if (d > radius)
                    {
                        pixels[idx] = Color.clear;
                        continue;
                    }

                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    Color c = skinColor;

                    // Shading gradient
                    c *= Mathf.Lerp(0.85f, 1.05f, ny);

                    // Eyes
                    Vector2 leftEyePos = new Vector2(0.36f, 0.56f);
                    Vector2 rightEyePos = new Vector2(0.64f, 0.56f);
                    float dLeftEye = Vector2.Distance(new Vector2(nx, ny), leftEyePos);
                    float dRightEye = Vector2.Distance(new Vector2(nx, ny), rightEyePos);

                    if (dLeftEye < 0.08f || dRightEye < 0.08f)
                    {
                        c = Color.white;
                        if (dLeftEye < 0.04f || dRightEye < 0.04f)
                        {
                            c = (styleIndex == 1) ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.12f, 0.4f, 0.85f); // Iris
                            if (dLeftEye < 0.02f || dRightEye < 0.02f) c = Color.black; // Pupil
                        }
                    }

                    // Eyebrows
                    if (ny > 0.65f && ny < 0.70f)
                    {
                        if (styleIndex == 1) // Rival: menacing downward eyebrows
                        {
                            float browSlant = (nx < 0.5f) ? (0.68f - (0.5f - nx) * 0.15f) : (0.68f - (nx - 0.5f) * 0.15f);
                            if (Mathf.Abs(ny - browSlant) < 0.025f && nx > 0.22f && nx < 0.78f) c = Color.black;
                        }
                        else // Hero: bold confident eyebrows
                        {
                            if (Mathf.Abs(ny - 0.67f) < 0.022f && ((nx > 0.24f && nx < 0.45f) || (nx > 0.55f && nx < 0.76f))) c = Color.black;
                        }
                    }

                    // Nose
                    if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.45f)) < 0.05f)
                    {
                        c *= 0.82f; // cartoon nose shadow
                    }

                    // Mouth
                    if (styleIndex == 1) // Rival: smug grin or scowl
                    {
                        if (ny > 0.25f && ny < 0.32f && Mathf.Abs(nx - 0.5f) < 0.16f)
                        {
                            c = new Color(0.2f, 0.05f, 0.05f); // open snarl
                        }
                    }
                    else // Hero: hearty punch-out grin
                    {
                        if (ny > 0.26f && ny < 0.33f && Mathf.Abs(nx - 0.5f) < 0.15f)
                        {
                            c = Color.white; // shining teeth
                        }
                    }

                    // Outline
                    if (d > radius - 3.5f)
                    {
                        c = Color.black;
                    }

                    pixels[idx] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public Sprite CreateFaceSprite(Texture2D faceTex)
        {
            if (faceTex == null) return null;
            return Sprite.Create(faceTex, new Rect(0, 0, faceTex.width, faceTex.height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
