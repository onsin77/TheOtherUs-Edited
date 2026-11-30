using UnityEngine.Events;
using UnityEngine.Rendering;
using Button = UnityEngine.UI.Button;

#nullable enable

namespace TheOtherRoles.Modules.UI;

public class MetaScreen
{
    private static AudioClip? hoverClip;
    private static AudioClip? selectClip;
    private static ResourceSprite? backgroundSprite;
    private static Sprite? buttonBorderSprite;
    private static Sprite? panelBorderSprite;

    public static Sprite? ButtonBorderSprite
    {
        get
        {
            if (buttonBorderSprite == null)
                buttonBorderSprite = CreateSliced("MetaUI.ButtonBorder.png", 200f, 24f);
            return buttonBorderSprite;
        }
    }

    public static Sprite? PanelBorderSprite
    {
        get
        {
            if (panelBorderSprite == null)
                panelBorderSprite = CreateSliced("MetaUI.PanelBorder.png", 200f, 40f);
            return panelBorderSprite;
        }
    }

    private static Sprite? CreateSliced(string path, float pixelsPerUnit, float cornerPixels)
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("TheOtherRoles.Resources." + path);
        if (stream == null) return null;
        var texture = stream.LoadTexture(true);
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(cornerPixels, cornerPixels, cornerPixels, cornerPixels));
        sprite?.Dont();
        return sprite;
    }

    private static TextMeshPro? cachedTextPrefab;

    public static TextMeshPro TextPrefab
    {
        get
        {
            if (cachedTextPrefab != null && cachedTextPrefab) return cachedTextPrefab;

            var hud = HudManager.Instance;
            if (hud?.TaskPanel != null && hud.TaskPanel.taskText != null)
                return cachedTextPrefab = hud.TaskPanel.taskText;

            var meeting = MeetingHud.Instance;
            if (meeting?.TitleText != null)
                return cachedTextPrefab = meeting.TitleText;

            foreach (var tmp in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TextMeshPro>()))
            {
                var cast = tmp.TryCast<TextMeshPro>();
                if (cast != null) return cachedTextPrefab = cast;
            }

            throw new InvalidOperationException("MetaScreen.TextPrefab: 场景中没有任何可用的 TextMeshPro 模板");
        }
    }

    private static ResourceSprite BackgroundSprite =>
        backgroundSprite ??= new ResourceSprite("MetaUI.ColorFullBase.png", 100f);

    public static AudioClip? GetHoverClip()
    {
        if (hoverClip == null) hoverClip = FindSound("UI_Hover");
        return hoverClip;
    }

    public static AudioClip? GetSelectClip()
    {
        if (selectClip == null) selectClip = FindSound("UI_Select");
        return selectClip;
    }

    private static AudioClip? FindSound(string name)
    {
        foreach (var clip in Resources.FindObjectsOfTypeAll(Il2CppType.Of<AudioClip>()))
        {
            var cast = clip.TryCast<AudioClip>();
            if (cast != null && cast.name.Contains(name)) return cast;
        }
        return null;
    }

    public GameObject screen { get; }
    private readonly Vector2 size;
    private GameObject? background;
    private bool isClosed;

    public Vector2 Size => size;

    private MetaScreen(Vector2 size, Transform parent, Vector3 localPosition, bool withBackground)
    {
        this.size = size;

        screen = UnityHelper.CreateObject("MetaScreen", parent, localPosition);
        screen.layer = LayerExpansion.GetUILayer();

        if (withBackground)
        {
            background = UnityHelper.CreateObject("Background", screen.transform, new Vector3(0f, 0f, 3f));
            var renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = PanelBorderSprite;
            renderer.color = Color.white;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(size.x + 0.3f, size.y + 0.3f);
            background.layer = LayerExpansion.GetUILayer();

            background.AddComponent<BoxCollider2D>().size = new Vector2(size.x + 0.3f, size.y + 0.3f);
            var blocker = background.AddComponent<PassiveButton>();
            blocker.OnMouseOver = new UnityEvent();
            blocker.OnMouseOut = new UnityEvent();
            blocker.OnClick = new Button.ButtonClickedEvent();
        }
    }

    public static MetaScreen GenerateWindow(Vector2 size, Transform parent, Vector3 localPosition,
        bool withBackground = true)
    {
        var result = new MetaScreen(size, parent, localPosition, withBackground);
        return result;
    }

    public void ApplyFitScale(float margin = 0.12f)
    {
        var cam = Camera.main;
        if (cam == null || screen == null) return;


        var halfH = cam.orthographicSize;
        var halfW = halfH * cam.aspect;


        var needW = size.x * 0.5f + 0.15f + margin;
        var needH = size.y * 0.5f + 0.15f + margin;

        var scale = Mathf.Min(1f, halfW / needW, halfH / needH);
        screen.transform.localScale = Vector3.one * scale;
    }

    public void CloseScreen()
    {
        if (isClosed) return;
        isClosed = true;
        if (screen != null) UObject.Destroy(screen);
    }

    public void SetWidget(MSDesigner designer) { }

    public void SetWidget(Func<MSDesigner, MSDesigner> builder, float titleHeight = 0f)
    {
        if (screen == null) return;
        var designer = new MSDesigner(this, size, titleHeight);
        builder(designer);
    }

    public void SetBackImage(ResourceSprite? sprite, float alpha = 0.2f)
    {
        if (background == null || sprite == null) return;
        var renderer = background.GetComponent<SpriteRenderer>();
        if (renderer == null) return;
        renderer.sprite = sprite.GetSprite();
        renderer.color = new Color(1f, 1f, 1f, alpha);
    }

    public static PassiveButton SetUpButton(GameObject obj, Vector2 size, string display, Color? color = null)
    {
        var normalColor = color ?? Color.white;

        obj.layer = LayerExpansion.GetUILayer();
        obj.transform.localScale = Vector3.one;

        var renderer = obj.AddComponent<SpriteRenderer>();
        var collider = obj.AddComponent<BoxCollider2D>();

        var text = UObject.Instantiate(TextPrefab);
        text.transform.SetParent(obj.transform);
        text.transform.localScale = Vector3.one;
        text.transform.localPosition = new Vector3(0f, 0f, -1f);

        renderer.sprite = ButtonBorderSprite;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        renderer.color = normalColor;

        text.alignment = TextAlignmentOptions.Center;
        text.text = display;
        text.color = Color.white;
        text.fontSizeMax = 2f;
        text.fontSizeMin = 1f;
        text.m_fontSizeBase = 3f;
        text.fontSize = 2f;
        text.enableAutoSizing = true;
        text.rectTransform.sizeDelta = new Vector2(size.x - 0.15f, size.y - 0.12f);
        text.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        collider.size = size;

        var button = obj.AddComponent<PassiveButton>();
        button.OnMouseOver = new UnityEvent();
        button.OnMouseOut = new UnityEvent();
        button.OnClick = new Button.ButtonClickedEvent();

        button.OnMouseOver.AddListener((UnityAction)(() =>
        {
            renderer.color = new Color(0f, 1f, 42f / 255f);
            var clip = GetHoverClip();
            if (clip != null) SoundManager.Instance.PlaySound(clip, false, 0.8f);
        }));
        button.OnMouseOut.AddListener((UnityAction)(() => renderer.color = normalColor));
        button.OnClick.AddListener((UnityAction)(() =>
        {
            var clip = GetSelectClip();
            if (clip != null) SoundManager.Instance.PlaySound(clip, false, 0.8f);
        }));

        return button;
    }

    public SubScreen CreateSubScreen(Vector2 size, Vector3 localPosition)
        => new(this, size, localPosition);

    private GameObject? scrollView;
    private GameObject? scrollInner;
    private Scroller? scroller;
    private BoxCollider2D? scrollerHitbox;
    private float scrollViewHeight;

    public MSDesigner CreateScrollArea(Vector2 size, Vector3 localPosition)
    {
        scrollView = UnityHelper.CreateObject("ScrollView", screen.transform, localPosition);
        scrollView.layer = LayerExpansion.GetUILayer();
        scrollView.AddComponent<SortingGroup>();

        var mask = UnityHelper.CreateObject<SpriteMask>("Mask", scrollView.transform, Vector3.zero);
        mask.sprite = new ResourceSprite("MetaUI.ColorFullBase.png", 8f).GetSprite();
        mask.transform.localScale = new Vector3(size.x, size.y, 1f);

        scrollInner = UnityHelper.CreateObject("Inner", scrollView.transform, new Vector3(0f, size.y * 0.5f, -0.1f));
        scrollInner.layer = LayerExpansion.GetUILayer();

        var scrollerObj = UnityHelper.CreateObject("HelpScroller", scrollView.transform, Vector3.zero);
        scrollerObj.layer = LayerExpansion.GetUILayer();
        scroller = scrollerObj.AddComponent<Scroller>();
        scroller.allowX = false;
        scroller.allowY = true;
        scroller.active = true;
        scroller.velocity = Vector2.zero;
        scroller.Inner = scrollInner.transform;
        scrollerHitbox = scrollerObj.AddComponent<BoxCollider2D>();
        scrollerHitbox.size = size;

        scrollViewHeight = size.y;
        return new MSDesigner(this, size, scrollInner.transform);
    }

    public void FinishScroll(MSDesigner designer, float extraScroll = 0.55f)
    {
        if (scroller == null || scrollView == null) return;

        var overflow = Mathf.Max(0f, designer.Used - scrollViewHeight + extraScroll);
        var baseY = scrollInner != null ? scrollInner.transform.localPosition.y : 0f;
        scroller.ContentYBounds = new FloatRange(baseY, baseY + overflow);
        scroller.ScrollbarYBounds = new FloatRange(0f, overflow);
        scroller.velocity = Vector2.zero;
        scroller.UpdateScrollBars();

        // SortingGroup 会把渲染顺序退化成子对象创建顺序，而 SetUpButton 里
        // SpriteRenderer 先于 TextMeshPro 创建，底板会盖住文字。显式分层修正。
        foreach (var renderer in scrollView.GetComponentsInChildren<MeshRenderer>(true))
            renderer.sortingOrder = 3000;

        foreach (var renderer in scrollView.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.sortingOrder = 2000;
            renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        if (scrollerHitbox != null)
            foreach (var button in scrollView.GetComponentsInChildren<PassiveButton>(true))
                button.ClickMask = scrollerHitbox;

        if (scrollInner != null && designer.CullEntries is { Count: > 0 } entries)
        {
            var culler = scrollView.AddComponent<ScrollCuller>();
            culler.Setup(scrollInner.transform, scrollViewHeight, entries);
        }
    }

    public class SubScreen(MetaScreen screen, Vector2 size, Vector3 localPosition)
    {
        public MetaScreen screen { get; } = screen;
        public Vector2 size { get; } = size;
        public Vector3 localPosition { get; } = localPosition;

        public MSDesigner CreateDesigner(float titleHeight = 0f)
            => new(screen, size, titleHeight, localPosition);
    }

    public class MSDesigner
    {
        public MetaScreen screen { get; }
        public Vector2 size { get; }
        private readonly Vector3 areaOffset;
        private readonly Transform contentParent;

        public List<(GameObject obj, float top, float bottom)>? CullEntries { get; }

        private void RecordCull(GameObject obj, float localY, float height)
        {
            CullEntries?.Add((obj, localY + height * 0.5f, localY - height * 0.5f));
        }
        private Vector2 origin;
        private float used;
        private Vector2 center;

        public Vector2 CurrentOrigin => origin - new Vector2(0f, used);
        public float Used => used;

        public void CustomUse(float amount) => used += amount;

        public MSDesigner(MetaScreen screen, Vector2 size, float titleHeight)
            : this(screen, size, titleHeight, Vector3.zero) { }

        public MSDesigner(MetaScreen screen, Vector2 size, float titleHeight, Vector3 areaOffset)
            : this(screen, size, titleHeight, areaOffset, null) { }

        public MSDesigner(MetaScreen screen, Vector2 size, float titleHeight, Vector3 areaOffset, Transform? parentOverride)
        {
            this.screen = screen;
            this.size = size;
            this.areaOffset = areaOffset;
            contentParent = parentOverride ?? screen.screen.transform;
            CullEntries = parentOverride != null ? new List<(GameObject, float, float)>() : null;
            origin = new Vector2(-size.x / 2f, size.y / 2f);
            used += titleHeight;
            center = new Vector2(origin.x + size.x * 0.5f, origin.y - size.y * 0.5f);
        }

        public MSDesigner(MetaScreen screen, Vector2 size, Transform scrollParent)
        {
            this.screen = screen;
            this.size = size;
            areaOffset = Vector3.zero;
            contentParent = scrollParent;
            origin = new Vector2(-size.x / 2f, 0f);
            used = 0f;
            center = new Vector2(origin.x + size.x * 0.5f, origin.y - size.y * 0.5f);
            CullEntries = new List<(GameObject, float, float)>();
        }

        public MSDesigner(MetaScreen screen, Vector2 size, Vector2 customOrigin, Vector3 areaOffset)
        {
            this.screen = screen;
            this.size = size;
            this.areaOffset = areaOffset;
            contentParent = screen.screen.transform;
            origin = customOrigin;
            used = 0f;
            center = new Vector2(origin.x + size.x * 0.5f, origin.y - size.y * 0.5f);
        }

        public void AddAbsolute(MetaContent content, Vector2 position)
        {
            var contentSize = content.GetSize();
            var obj = UnityHelper.CreateObject("Absolute", contentParent,
                areaOffset + new Vector3(center.x + position.x, origin.y - position.y - contentSize.y * 0.5f, -10f));
            obj.layer = LayerExpansion.GetUILayer();
            content.Generate(obj);
            content.PostBuilder?.Invoke(obj);
            RecordCull(obj, origin.y - position.y - contentSize.y * 0.5f, contentSize.y);
        }

        public void AddTopic(params MetaContent[] contents)
        {
            float totalWidth = 0f;
            float maxHeight = 0f;
            foreach (var c in contents)
            {
                var vec = c.GetSize();
                totalWidth += vec.x;
                if (vec.y > maxHeight) maxHeight = vec.y;
            }

            float offsetX = -totalWidth * 0.5f;
            foreach (var c in contents)
            {
                var vec = c.GetSize();
                var obj = UnityHelper.CreateObject("Content", contentParent,
                    areaOffset + new Vector3(center.x + offsetX + vec.x * 0.5f, CurrentOrigin.y - maxHeight * 0.5f, -10f));
                obj.layer = LayerExpansion.GetUILayer();
                offsetX += vec.x;

                c.Generate(obj);
                c.PostBuilder?.Invoke(obj);
                RecordCull(obj, CurrentOrigin.y - maxHeight * 0.5f, vec.y);
            }

            used += maxHeight;
        }

        public PassiveButton AddButton(Vector2 buttonSize, string name, string display)
        {
            var obj = UnityHelper.CreateObject(name, contentParent, Vector3.zero);
            var button = SetUpButton(obj, buttonSize, display);
            var btnY = CurrentOrigin.y - 0.06f - buttonSize.y * 0.5f;
            obj.transform.localPosition = areaOffset + new Vector3(center.x, btnY, -10f);
            RecordCull(obj, btnY, buttonSize.y);
            used += 0.12f + buttonSize.y;
            return button;
        }

        public PassiveButton AddButton(float width, string name, string display)
            => AddButton(new Vector2(width, 0.4f), name, display);

        public MSDesigner[] Split(int division)
        {
            var result = new MSDesigner[division];
            for (var i = 0; i < division; i++)
                result[i] = new MSDesigner(screen, new Vector2(size.x / division, size.y - used),
                    origin + new Vector2(i * size.x / division, -used), areaOffset);
            return result;
        }

        public MSDesigner[] SplitVertically(float[] ratios)
        {
            var sum = ratios.Sum();
            var result = new MSDesigner[ratios.Length];
            float x = 0f;
            for (var i = 0; i < ratios.Length; i++)
            {
                result[i] = new MSDesigner(screen, new Vector2(size.x * ratios[i] / sum, size.y - used),
                    origin + new Vector2(x, -used), areaOffset);
                x += size.x * ratios[i] / sum;
            }
            return result;
        }

        public MSDesigner[] SplitHorizontally(float[] ratios)
        {
            var sum = ratios.Sum();
            var result = new MSDesigner[ratios.Length];
            float y = 0f;
            for (var i = 0; i < ratios.Length; i++)
            {
                var h = (size.y - used) * ratios[i] / sum;
                result[i] = new MSDesigner(screen, new Vector2(size.x, h),
                    origin + new Vector2(0, -used - y), areaOffset);
                y += h;
            }
            return result;
        }

        public void AddPageTopic(int currentPage, bool hasPrev, bool hasNext, Action<int> changePage)
        {
            MetaContent prev = hasPrev
                ? new MSButton(0.4f, 0.4f, "<<", FontStyles.Bold, () => changePage(-1))
                : new MSMargin(0.5f);
            MetaContent next = hasNext
                ? new MSButton(0.4f, 0.4f, ">>", FontStyles.Bold, () => changePage(1))
                : new MSMargin(0.5f);

            AddTopic(prev, new MSString(0.5f, (currentPage + 1).ToString(),
                TextAlignmentOptions.Center, FontStyles.Bold), next);
        }
    }
}
