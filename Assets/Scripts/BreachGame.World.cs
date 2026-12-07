using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

// La partida conserva sus coordenadas de mapa. La vista las proyecta sobre el suelo XZ.
public partial class BreachGame
{
    static readonly Rect MapFrame = new Rect(10, 70, 1000, 620);
    static readonly Vector2 MeetingPoint = new Vector2(MapW / 2, MapH / 2);
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Camera worldCamera;
    Light worldLight;
    Material worldMaterial;
    MaterialPropertyBlock worldProperties;
    Transform worldRoot, roundRoot;
    Transform[] agentModels;
    Renderer[] consoleScreens;
    SpriteRenderer[] agentSprites;
    Vector3[] lastAgentPositions;
    float lookYaw, lookPitch;
    bool lookReleased;
    const float MouseSensitivity = .15f;

    static Vector3 WorldPosition(Vector2 p, float height = 0)
    {
        return new Vector3((p.x - MapW / 2) / MapUnitsPerMeter, height, (MapH / 2 - p.y) / MapUnitsPerMeter);
    }

    void CreateWorld()
    {
        worldRoot = new GameObject("Centro de datos").transform;
        worldRoot.SetParent(transform);
        worldCamera = Camera.main;
        if (worldCamera == null)
            worldCamera = new GameObject("Cámara del centro de datos").AddComponent<Camera>();

        worldCamera.orthographic = true;
        PositionMapCamera(false);
        worldCamera.clearFlags = CameraClearFlags.SolidColor;
        worldCamera.backgroundColor = background;
        worldCamera.nearClipPlane = .1f;
        worldCamera.farClipPlane = 80;

        worldLight = new GameObject("Iluminación del centro de datos").AddComponent<Light>();
        worldLight.transform.SetParent(worldRoot);
        worldLight.transform.rotation = Quaternion.Euler(48, -37, 0);
        worldLight.type = LightType.Directional;
        worldLight.color = new Color(.79f, .88f, 1f);
        worldLight.shadows = LightShadows.Soft;

        worldMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        worldMaterial.SetFloat("_Smoothness", .24f);
        worldProperties = new MaterialPropertyBlock();

        worldMaterial.EnableKeyword("_EMISSION");
        BuildDataCenter();
    }

    void PositionMapCamera(bool preview)
    {
        worldCamera.orthographic = true;
        float pitch = preview ? 62f : 72f;
        const float yaw = 0f;
        worldCamera.orthographicSize = 9.50f;
        worldCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        worldCamera.transform.position = -worldCamera.transform.forward * 34 + Vector3.up * .30f;
    }

    void PositionPlayerCamera()
    {
        worldCamera.orthographic = false;
        worldCamera.fieldOfView = 69f;
        worldCamera.nearClipPlane = .075f;
        worldCamera.transform.SetPositionAndRotation(WorldPosition(player.pos, 1.36f),
            Quaternion.Euler(lookPitch, lookYaw, 0));
    }

    Vector2 CameraRelativeMovement(Vector2 input)
    {
        Vector3 direction = Quaternion.Euler(0, lookYaw, 0) * new Vector3(input.x, 0, -input.y);
        return new Vector2(direction.x, -direction.z).normalized;
    }

    void UpdateFirstPersonInput()
    {
        if (phase != Phase.Playing || !Application.isFocused)
        {
            ReleaseLook();
            return;
        }

        if (Press(Key.Escape))
        {
            lookReleased = true;
            ReleaseLook();
            return;
        }

        Mouse mouse = Mouse.current;
        if (lookReleased)
        {
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Vector2 cursor = mouse.position.ReadValue();
            if (!worldCamera.pixelRect.Contains(cursor)) return;
            lookReleased = false;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        if (mouse == null) return;
        Vector2 delta = mouse.delta.ReadValue() * MouseSensitivity;
        lookYaw = Mathf.Repeat(lookYaw + delta.x, 360);
        lookPitch = Mathf.Clamp(lookPitch - delta.y, -72, 72);
    }

    static void ReleaseLook()
    {
        if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CreateRoundModels()
    {
        if (roundRoot != null)
        {
            roundRoot.gameObject.SetActive(false);
            Destroy(roundRoot.gameObject);
        }

        roundRoot = new GameObject("Agentes y consolas").transform;
        roundRoot.SetParent(worldRoot);
        consoleScreens = new Renderer[nodes.Count];
        for (int i = 0; i < nodes.Count; i++)
        {
            Node node = nodes[i];
            Vector3 position = WorldPosition(node.pos);
            consoleScreens[i] = BuildConsole(position, node);
        }

        agentModels = new Transform[actors.Count];
        agentSprites = new SpriteRenderer[actors.Count];
        lastAgentPositions = new Vector3[actors.Count];
        for (int i = 0; i < actors.Count; i++)
        {
            Actor actor = actors[i];
            Transform model = new GameObject(actor.name).transform;
            model.SetParent(roundRoot);
            model.position = lastAgentPositions[i] = WorldPosition(actor.pos);
            agentModels[i] = model;
            Block(model, "Huella del operador", new Vector3(0, .032f, 0),
                new Vector3(.79f, .018f, .63f), panel, PrimitiveType.Cylinder);
            var sprite = new GameObject("Operador", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sprite.transform.SetParent(model, false);
            sprite.transform.localPosition = Vector3.up * .65f;
            sprite.sprite = preGame.Portrait(actor.color);
            agentSprites[i] = sprite;
        }
    }

    Renderer Block(Transform parent, string part, Vector3 position, Vector3 size, Color color, PrimitiveType shape = PrimitiveType.Cube, bool glow = false)
    {
        GameObject model = GameObject.CreatePrimitive(shape);
        model.name = part;
        model.transform.SetParent(parent, false);
        model.transform.localPosition = position;
        model.transform.localScale = size;
        Destroy(model.GetComponent<Collider>());
        Renderer renderer = model.GetComponent<Renderer>();
        renderer.sharedMaterial = worldMaterial;
        SetModelColor(renderer, color, glow);
        return renderer;
    }

    void SetModelColor(Renderer renderer, Color color, bool glow = false)
    {
        worldProperties.SetColor(BaseColor, color);
        worldProperties.SetColor("_EmissionColor", glow ? color * .65f : Color.black);
        renderer.SetPropertyBlock(worldProperties);
    }

    void LateUpdate()
    {
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0) return;

        float offsetX = (Screen.width - 1280 * scale) / 2;
        float offsetY = (Screen.height - 720 * scale) / 2;
        bool preview = phase == Phase.Menu && preGame.ShowsMap;
        bool showWorld = phase != Phase.Menu && phase != Phase.End;
        if (showWorld) PositionPlayerCamera();
        else PositionMapCamera(preview);
        Rect frame = preview ? UIManager.MapPreview : MapFrame;
        worldCamera.pixelRect = new Rect(offsetX + frame.x * scale,
            Screen.height - offsetY - frame.yMax * scale, frame.width * scale, frame.height * scale);
        worldCamera.aspect = frame.width / frame.height;

        worldRoot.gameObject.SetActive(showWorld || preview);
        if (roundRoot != null) roundRoot.gameObject.SetActive(showWorld);
        if (preview) worldLight.intensity = 1.65f;
        if (!showWorld) return;

        worldLight.intensity = nodes[3].down && !playerBlackhat ? .55f : 1.65f;
        for (int i = 0; i < nodes.Count; i++)
        {
            Color status = nodes[i].down ? red : nodes[i].color;
            SetModelColor(consoleScreens[i], status, true);
            SetModelColor(commandIndicators[i], status, true);
            SetModelColor(commandMonitor[i], status, true);
        }

        for (int i = 0; i < actors.Count; i++)
        {
            Actor actor = actors[i];
            Transform model = agentModels[i];
            model.gameObject.SetActive(actor != player);
            if (actor == player) continue;
            Vector3 position = WorldPosition(actor.pos);
            Vector3 movement = position - lastAgentPositions[i];
            SpriteRenderer sprite = agentSprites[i];
            if (Mathf.Abs(movement.x) > .001f)
                sprite.flipX = movement.x < 0;
            model.position = position;
            Vector3 facing = position - worldCamera.transform.position;
            facing.y = 0;
            if (facing.sqrMagnitude > .001f) sprite.transform.rotation = Quaternion.LookRotation(facing);
            sprite.transform.localScale = actor.alive ? Vector3.one : Vector3.one * .73f;
            sprite.transform.localPosition = Vector3.up * (actor.alive ? .65f : .29f);
            lastAgentPositions[i] = position;
            Color suit = actor == player && spoofTime > 0 ? actors[1].color : actor.color;
            Sprite portrait = preGame.Portrait(suit);
            if (sprite.sprite != portrait) sprite.sprite = portrait;
            sprite.color = actor.alive ? Color.white : new Color(.56f, .66f, .76f, .81f);
        }
    }

    void DrawWorldLabels()
    {
        foreach (Node node in nodes)
            WorldLabel(node.pos, 1.15f, node.name + (node.down ? "  ·  E REPARAR" : ""), 200);

        WorldLabel(MeetingPoint, .64f, "REUNIÓN", 88);
        foreach (Actor actor in actors)
            if (actor != player) WorldLabel(actor.pos, actor.alive ? 1.45f : .65f, actor.name + (actor.alive ? "" : " †"), 190);

        if (phase == Phase.Playing)
        {
            float x = MapFrame.width / 2, y = MapFrame.height / 2;
            if (lookReleased)
                Text(new Rect(x - 230, y + 38, 460, 30), "Haz clic en la vista para mirar", center);
            else
            {
                DrawRect(new Rect(x - 7, y - 1, 14, 2), white);
                DrawRect(new Rect(x - 1, y - 7, 2, 14), white);
            }
        }
        if (nodes[3].down && !playerBlackhat)
            Text(new Rect(20, 12, 360, 30), "ENERGÍA CRÍTICA · VISIBILIDAD REDUCIDA", small);
    }

    void WorldLabel(Vector2 position, float height, string text, float width)
    {
        Vector3 point = WorldPosition(position, height);
        Vector3 viewport = worldCamera.WorldToViewportPoint(point);
        if (viewport.z < .3f || viewport.z > 11f || viewport.x < .06f || viewport.x > .94f ||
            viewport.y < .08f || viewport.y > .95f) return;
        Rect bounds = new Rect(viewport.x * MapFrame.width - width / 2, (1 - viewport.y) * MapFrame.height - 17, width, 19);
        Rect shadow = new Rect(bounds.x + 1, bounds.y + 1.5f, bounds.width, bounds.height);
        Text(shadow, text, mapShadow);
        Text(bounds, text, mapName);
    }
}
