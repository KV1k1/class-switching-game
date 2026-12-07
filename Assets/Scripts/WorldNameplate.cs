using UnityEngine;
using UnityEngine.UI;

public sealed class WorldNameplate : MonoBehaviour
{
    Transform subject;
    float height;
    Transform player;
    RectTransform label;
    RectTransform canvas;
    Camera view;
    CanvasGroup visibility;

    public static void Attach(Transform canvasRoot, Transform subject, string name, float height)
    {
        GameObject display = new GameObject(name + " Nameplate", typeof(RectTransform), typeof(CanvasGroup));
        display.transform.SetParent(canvasRoot, false);
        WorldNameplate position = display.AddComponent<WorldNameplate>();
        position.subject = subject;
        position.height = height;
        position.canvas = (RectTransform)canvasRoot;
        position.label = (RectTransform)display.transform;
        position.label.anchorMin = position.label.anchorMax = new Vector2(0.5f, 0.5f);
        position.label.sizeDelta = new Vector2(260f, 32f);
        position.visibility = display.GetComponent<CanvasGroup>();
        position.visibility.blocksRaycasts = false;
        GameObject hero = GameObject.FindGameObjectWithTag("Player");
        if (hero != null) position.player = hero.transform;

        Text text = display.AddComponent<Text>();
        text.font = GameUiTheme.Display;
        text.text = name;
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 21;
        text.fontStyle = FontStyle.Bold;
        text.color = GameUiTheme.Gold;
        text.raycastTarget = false;
        Outline outline = display.AddComponent<Outline>();
        outline.effectColor = new Color(0.03f, 0.04f, 0.07f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    void LateUpdate()
    {
        if (subject == null)
        {
            Destroy(gameObject);
            return;
        }

        if (view == null) view = Camera.main;
        if (view == null || (player != null && (player.position - subject.position).sqrMagnitude > 22f * 22f))
        {
            visibility.alpha = 0f;
            return;
        }

        Vector3 screenPoint = view.WorldToScreenPoint(subject.position + Vector3.up * height);
        Vector2 position = default;
        bool visible = screenPoint.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas, screenPoint, null, out position);
        visibility.alpha = visible ? 1f : 0f;
        if (visible) label.anchoredPosition = position;
    }
}
