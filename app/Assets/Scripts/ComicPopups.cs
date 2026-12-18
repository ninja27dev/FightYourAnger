using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MugshotMayhem
{
    public class ComicPopups : MonoBehaviour
    {
        public static ComicPopups Instance { get; private set; }

        private Canvas worldCanvas;
        private static readonly string[] COMIC_WORDS = { "BONK!", "POW!", "OOF!", "WHAM!", "KAPOW!", "SMACK!", "CRUNCH!" };

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                SetupCanvas();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SetupCanvas()
        {
            GameObject canvasObj = new GameObject("ComicWorldCanvas");
            canvasObj.transform.SetParent(transform);
            worldCanvas = canvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 20;

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(100, 100);
        }

        public void SpawnComicText(Vector3 worldPos, string customText = null, Color? customColor = null)
        {
            string textToShow = customText ?? COMIC_WORDS[Random.Range(0, COMIC_WORDS.Length)];
            Color textColor = customColor ?? GetRandomComicColor();

            GameObject popupObj = new GameObject("PopupText");
            popupObj.transform.SetParent(worldCanvas.transform);
            popupObj.transform.position = worldPos + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 1.4f), -0.5f);
            popupObj.transform.localScale = Vector3.one * 0.015f;

            Text txt = popupObj.AddComponent<Text>();
            txt.text = textToShow;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = 42;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = textColor;

            // Comic outline shadow
            Outline outline = popupObj.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3, -3);

            StartCoroutine(AnimatePopup(popupObj, txt));
        }

        public void SpawnDefeatPoof(Vector3 worldPos)
        {
            // Spawn cartoon dust puff & stars
            GameObject poofGroup = new GameObject("DefeatPoof");
            poofGroup.transform.position = worldPos + Vector3.up * 1.0f;

            // Spawn 3 spinning stars
            for (int i = 0; i < 4; i++)
            {
                GameObject star = CreateCartoonStar(poofGroup.transform, i * 90f);
            }

            Destroy(poofGroup, 1.2f);
        }

        private GameObject CreateCartoonStar(Transform parent, float baseAngle)
        {
            GameObject star = GameObject.CreatePrimitive(PrimitiveType.Quad);
            star.name = "DizzyStar";
            star.transform.SetParent(parent);
            star.transform.localPosition = Vector3.zero;
            star.transform.localScale = Vector3.one * 0.45f;

            Destroy(star.GetComponent<Collider>());

            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(1.0f, 0.88f, 0.1f, 1.0f);
            star.GetComponent<MeshRenderer>().material = mat;

            star.AddComponent<StarOrbit>().angle = baseAngle;
            return star;
        }

        private Color GetRandomComicColor()
        {
            Color[] colors = {
                new Color(1f, 0.25f, 0.25f), // Red
                new Color(1f, 0.85f, 0.1f),  // Yellow
                new Color(0.2f, 0.9f, 0.3f),  // Green
                new Color(0.25f, 0.7f, 1f),  // Cyan
                new Color(1f, 0.4f, 0.9f)   // Pink
            };
            return colors[Random.Range(0, colors.Length)];
        }

        private System.Collections.IEnumerator AnimatePopup(GameObject obj, Text txt)
        {
            float duration = 0.75f;
            float elapsed = 0f;
            Vector3 startPos = obj.transform.position;
            Vector3 targetPos = startPos + Vector3.up * 1.2f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;

                // Bouncy elastic spring in
                float scale = (t < 0.3f) ? Mathf.Sin(t / 0.3f * Mathf.PI * 0.5f) * 1.4f : Mathf.Lerp(1.4f, 1.0f, (t - 0.3f) / 0.7f);
                obj.transform.localScale = Vector3.one * (0.018f * scale);
                obj.transform.position = Vector3.Lerp(startPos, targetPos, t);

                if (t > 0.6f)
                {
                    Color c = txt.color;
                    c.a = Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
                    txt.color = c;
                }

                yield return null;
            }

            Destroy(obj);
        }
    }

    public class StarOrbit : MonoBehaviour
    {
        public float angle;
        private float radius = 0.5f;

        private void Update()
        {
            angle += Time.deltaTime * 360f;
            float rad = angle * Mathf.Deg2Rad;
            transform.localPosition = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * 0.25f, Mathf.Sin(rad) * radius);
            transform.Rotate(0, 0, 500f * Time.deltaTime);
        }
    }
}
