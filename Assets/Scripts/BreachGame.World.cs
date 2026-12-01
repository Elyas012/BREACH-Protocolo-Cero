using UnityEngine;
using UnityEngine.Rendering;

// La partida conserva sus coordenadas de mapa. La vista las proyecta sobre el suelo XZ.
public partial class BreachGame
{
    static readonly Rect MapFrame = new Rect(10, 70, MapW, MapH);
    static readonly Vector2 MeetingPoint = new Vector2(500, 310);
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Camera worldCamera;
    Light worldLight;
    Material worldMaterial;
    MaterialPropertyBlock worldProperties;
    Transform worldRoot, roundRoot;
    Transform[] agentModels;
    Renderer[] agentSuits, consoleScreens;
    Vector3[] lastAgentPositions;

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
        worldCamera.orthographicSize = 8.65f;
        worldCamera.transform.rotation = Quaternion.Euler(72, 0, 0);
        worldCamera.transform.position = -worldCamera.transform.forward * 34 + Vector3.up * .25f;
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
        agentSuits = new Renderer[actors.Count];
        lastAgentPositions = new Vector3[actors.Count];
        for (int i = 0; i < actors.Count; i++)
        {
            Actor actor = actors[i];
            Transform model = new GameObject(actor.name).transform;
            model.SetParent(roundRoot);
            model.position = lastAgentPositions[i] = WorldPosition(actor.pos);
            agentModels[i] = model;
            agentSuits[i] = Block(model, "Traje", Vector3.up * .64f, new Vector3(.54f, .64f, .48f), actor.color, PrimitiveType.Capsule);
            Block(model, "Visor", new Vector3(0, .89f, .22f), new Vector3(.34f, .16f, .13f), white);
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
        worldCamera.pixelRect = new Rect(offsetX + MapFrame.x * scale,
            Screen.height - offsetY - MapFrame.yMax * scale, MapFrame.width * scale, MapFrame.height * scale);
        worldCamera.aspect = MapFrame.width / MapFrame.height;

        bool showWorld = phase != Phase.Menu && phase != Phase.End;
        worldRoot.gameObject.SetActive(showWorld);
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
            Vector3 position = WorldPosition(actor.pos);
            Vector3 movement = position - lastAgentPositions[i];
            if (movement.sqrMagnitude > .000001f)
                model.rotation = Quaternion.LookRotation(movement);
            model.position = position;
            model.localScale = actor.alive ? Vector3.one : new Vector3(1f, .38f, 1f);
            lastAgentPositions[i] = position;
            Color color = actor == player && spoofTime > 0 ? colors[1] : actor.color;
            SetModelColor(agentSuits[i], actor.alive ? color : Color.Lerp(color, panel, .7f));
        }
    }

    void DrawWorldLabels()
    {
        foreach (Node node in nodes)
            WorldLabel(node.pos, 1.15f, node.name + (node.down ? "  ·  E REPARAR" : ""), 200);

        WorldLabel(MeetingPoint, .64f, "REUNIÓN", 88);
        foreach (Actor actor in actors)
            WorldLabel(actor.pos, actor.alive ? 1.45f : .65f, actor.name + (actor.alive ? "" : " †"), 54);

        if (nodes[3].down && !playerBlackhat)
            Text(new Rect(20, 12, 360, 30), "ENERGÍA CRÍTICA · VISIBILIDAD REDUCIDA", small);
    }

    void WorldLabel(Vector2 position, float height, string text, float width)
    {
        Vector3 viewport = worldCamera.WorldToViewportPoint(WorldPosition(position, height));
        Rect bounds = new Rect(viewport.x * MapW - width / 2, (1 - viewport.y) * MapH - 17, width, 19);
        Rect shadow = new Rect(bounds.x + 1, bounds.y + 1.5f, bounds.width, bounds.height);
        Text(shadow, text, mapShadow);
        Text(bounds, text, mapName);
    }
}
