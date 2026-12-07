using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class BreachGame
{
    const float MapUnitsPerMeter = 40f;
    const float AgentRadius = 12f;
    const float CrossWidth = 26.3f, CrossDepth = 3.28f;
    const float SpineWidth = 2.18f, SpineDepth = 16.2f;
    const float RoomWidth = 9.85f, RoomDepth = 5.48f;
    static readonly Vector2 ConsoleSize = new Vector2(1.56f, .92f);
    static readonly Vector2 TableSize = new Vector2(2.35f, 1.35f);
    static readonly Color RoomMetal = new Color(.23f, .30f, .40f);
    static readonly Color Deck = new Color(.12f, .17f, .24f);
    static readonly Color Grate = new Color(.25f, .33f, .43f);

    // El índice conserva la asignación de nodos, tareas y apagón del prototipo.
    static readonly (string name, Vector2 position, Color accent)[] Stations =
    {
        ("BASE DE DATOS", new Vector2(258, 502), new Color(.26f, 1f, .48f)),
        ("FIREWALL", new Vector2(862, 178), new Color(.20f, .76f, 1f)),
        ("AUTENTICACIÓN", new Vector2(258, 178), new Color(.78f, .38f, 1f)),
        ("ENERGÍA Y RED", new Vector2(862, 502), new Color(1f, .57f, .19f))
    };

    readonly List<Rect> mapObstacles = new List<Rect>();
    Renderer[] commandIndicators, commandMonitor;
    Material perimeterGlass;
    Mesh walkwayGrate;
    readonly List<Rect> routeObstacles = new List<Rect>();
    readonly List<Vector2> routeCorners = new List<Vector2>();
    float[,] routeLinks;

    void CreateNodes()
    {
        foreach (var station in Stations)
            nodes.Add(new Node { name = station.name, pos = station.position, color = station.accent });
    }

    void BuildDataCenter()
    {
        Block(worldRoot, "Plataforma de acero", new Vector3(0, -.26f, 0), new Vector3(MapW / MapUnitsPerMeter, .5f, MapH / MapUnitsPerMeter), Deck);
        foreach (var station in Stations)
        {
            Vector3 center = WorldPosition(station.position);
            Transform room = new GameObject(station.name).transform;
            room.SetParent(worldRoot, false);
            room.localPosition = center;

            float outer = Mathf.Sign(center.z);
            Color accent = station.accent;
            Light lighting = new GameObject("Luz de ambiente", typeof(Light)).GetComponent<Light>();
            lighting.transform.SetParent(room, false);
            lighting.transform.localPosition = new Vector3(0, 2.35f, outer * 1.3f);
            lighting.type = LightType.Point;
            lighting.range = 5.5f;
            lighting.color = Color.Lerp(accent, Color.white, .35f);
            lighting.intensity = 2.8f;
            lighting.shadows = LightShadows.None;
            Color tile = Color.Lerp(Deck, accent, .28f);
            Block(room, "Base del módulo", new Vector3(0, -.102f, 0),
                new Vector3(10.05f, .18f, 5.65f), Color.Lerp(Deck, accent, .13f));
            Block(room, "Fascia iluminada", new Vector3(0, -.011f, -outer * 2.80f),
                new Vector3(10.02f, .034f, .075f), accent, glow: true);
            for (int row = -1; row <= 1; row++)
            {
                for (int column = -2; column <= 2; column++)
                {
                    Color floor = (row + column) % 2 == 0 ? tile : Color.Lerp(tile, Deck, .35f);
                    Block(room, "Baldosa", new Vector3(column * 1.98f, -.02f, row * 1.83f), new Vector3(1.93f, .05f, 1.78f), floor);
                }
            }

            Block(room, "Umbral de la estación", new Vector3(0, .022f, -outer * 2.73f), new Vector3(RoomWidth, .04f, .10f), accent, glow: true);
            Block(room, "Borde de sala", new Vector3(Mathf.Sign(center.x) * 4.94f, .022f, 0), new Vector3(.10f, .04f, RoomDepth), accent, glow: true);
            Block(room, "Muro técnico", new Vector3(0, .56f, outer * 3.46f), new Vector3(10.65f, 1.12f, .30f), RoomMetal);
            Block(room, "Guía luminosa", new Vector3(0, 1.13f, outer * 3.46f), new Vector3(10.65f, .045f, .12f), accent, glow: true);
            Block(room, "Tapacanto lateral", new Vector3(Mathf.Sign(center.x) * 5.68f, .32f, outer * .35f), new Vector3(.24f, .64f, 6.5f), RoomMetal);
            RegisterObstacle(station.position, ConsoleSize);
        }

        BuildDatabase(WorldPosition(Stations[0].position), Stations[0].accent);
        BuildRacks(WorldPosition(Stations[1].position), Stations[1].accent, false);
        BuildRacks(WorldPosition(Stations[2].position), Stations[2].accent, true);
        BuildPower(WorldPosition(Stations[3].position), Stations[3].accent);
        BuildWallDisplay(WorldPosition(Stations[0].position) + new Vector3(2.9f, 0, -3.28f), Stations[0].accent, 1);
        BuildWallDisplay(WorldPosition(Stations[1].position) + new Vector3(3.4f, 0, 3.27f), Stations[1].accent, -1);
        BuildWallDisplay(WorldPosition(Stations[2].position) + new Vector3(-3.4f, 0, 3.27f), Stations[2].accent, -1);
        BuildWallDisplay(WorldPosition(Stations[3].position) + new Vector3(2.9f, 0, -3.28f), Stations[3].accent, 1);
        BuildFirewallPerimeter(WorldPosition(Stations[1].position), Stations[1].accent);
        for (int index = 0; index < Stations.Length; index++)
        {
            var station = Stations[index];
            Vector3 center = WorldPosition(station.position);
            BuildStationBeacon(center, station.accent);
            BuildStationDisplay(center, station.accent, index);
            BuildSideWorkstations(center, station.accent, index == 3);
        }
        BuildCommandCenter();
        BuildServiceRoutes();
    }

    void BuildSideWorkstations(Vector3 center, Color accent, bool power)
    {
        float outer = Mathf.Sign(center.x);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 station = center + new Vector3(outer * 4.18f, 0, i * 1.53f);
            Vector2 footprint = new Vector2(1.05f, 1.65f);
            Block(worldRoot, power ? "Armario de distribución" : "Mesa auxiliar", station + Vector3.up * .34f,
                new Vector3(.88f, .68f, 1.62f), RoomMetal);
            Block(worldRoot, "Borde del equipo", station + new Vector3(-outer * .448f, .58f, 0),
                new Vector3(.045f, .07f, 1.37f), accent, glow: true);
            for (int slot = -1; slot <= 1; slot++)
            {
                Vector3 module = station + new Vector3(outer * .16f, .73f, slot * .46f);
                Block(worldRoot, "Módulo auxiliar", module, new Vector3(.47f, .12f, .38f), panel);
                Block(worldRoot, "Lectura auxiliar", module + Vector3.up * .069f,
                    new Vector3(.29f, .026f, .19f), accent, glow: true);
            }
            RegisterProp(station, footprint);
        }
    }

    void BuildStationDisplay(Vector3 center, Color accent, int stationIndex)
    {
        Color screen = Color.Lerp(panel, accent, .15f);
        float rear = Mathf.Sign(center.z);
        Vector3 anchor = center + new Vector3(0, .14f, rear * .36f);
        Block(worldRoot, "Consola de proyección", anchor + Vector3.up * .24f,
            new Vector3(1.43f, .44f, .19f), RoomMetal);

        Vector3 display = center + new Vector3(0, 1.10f, rear * .36f);
        Block(worldRoot, "Pantalla técnica", display, new Vector3(1.84f, .92f, .082f), screen);
        Vector3 face = display + Vector3.back * .052f;
        FrameDisplay(face, accent);
        switch (stationIndex)
        {
            case 0:
                for (int row = -1; row <= 1; row++)
                {
                    Block(worldRoot, "Banco de almacenamiento", face + new Vector3(0, row * .20f, 0),
                        new Vector3(.90f, .09f, .047f), accent, glow: true);
                    Block(worldRoot, "Actividad del banco", face + new Vector3(.55f, row * .20f, 0),
                        new Vector3(.075f, .065f, .045f), white, glow: true);
                }
                break;
            case 1:
                DisplaySymbol(face, accent, new Vector2(-.37f, .24f), new Vector2(.37f, .24f),
                    new Vector2(.29f, -.09f), new Vector2(0, -.29f), new Vector2(-.29f, -.09f), new Vector2(-.37f, .24f));
                DisplaySymbol(face, white, new Vector2(-.13f, -.012f), new Vector2(-.03f, -.11f), new Vector2(.16f, .11f));
                break;
            case 2:
                Block(worldRoot, "Credencial de acceso", face + new Vector3(-.39f, .035f, 0),
                    new Vector3(.23f, .23f, .045f), accent, PrimitiveType.Sphere, true);
                DisplaySymbol(face, accent, new Vector2(-.63f, -.24f), new Vector2(-.54f, -.13f),
                    new Vector2(-.25f, -.13f), new Vector2(-.15f, -.24f));
                for (int row = -1; row <= 1; row++)
                    Block(worldRoot, "Permiso de operador", face + new Vector3(.35f, row * .17f, 0),
                        new Vector3(.47f, .047f, .043f), accent, glow: true);
                break;
            case 3:
                DisplaySymbol(face, accent, new Vector2(-.64f, -.14f), new Vector2(-.36f, .15f),
                    new Vector2(-.12f, -.10f), new Vector2(.15f, .20f), new Vector2(.36f, .02f), new Vector2(.66f, .25f));
                DisplaySymbol(face, accent, new Vector2(-.12f, -.10f), new Vector2(.25f, -.24f), new Vector2(.36f, .02f));
                break;
        }
    }

    void FrameDisplay(Vector3 center, Color accent)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            Block(worldRoot, "Marco luminoso", center + new Vector3(0, side * .44f, 0),
                new Vector3(1.82f, .025f, .035f), accent, glow: true);
            Block(worldRoot, "Marco luminoso", center + new Vector3(side * .895f, 0, 0),
                new Vector3(.025f, .88f, .035f), accent, glow: true);
        }
    }

    void DisplaySymbol(Vector3 center, Color accent, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 delta = points[i] - points[i - 1];
            Vector3 midpoint = center + (Vector3)((points[i] + points[i - 1]) * .5f);
            Renderer segment = Block(worldRoot, "Trazo luminoso", midpoint,
                new Vector3(delta.magnitude + .02f, .033f, .04f), accent, glow: true);
            segment.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }

    void BuildStationBeacon(Vector3 center, Color accent)
    {
        Block(worldRoot, "Base del nodo", center + Vector3.up * .045f,
            new Vector3(2.06f, .09f, 1.45f), RoomMetal);
        foreach (float side in new[] { -1f, 1f })
        {
            Block(worldRoot, "Guía del nodo", center + new Vector3(side * .96f, .10f, 0),
                new Vector3(.065f, .035f, 1.30f), accent, glow: true);
            Block(worldRoot, "Borde de acceso", center + new Vector3(0, .026f, side * .83f),
                new Vector3(1.92f, .027f, .077f), accent, glow: true);
        }
    }

    void BuildFirewallPerimeter(Vector3 center, Color accent)
    {
        perimeterGlass = new Material(worldMaterial);
        perimeterGlass.SetFloat("_Surface", 1);
        perimeterGlass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        perimeterGlass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        perimeterGlass.SetFloat("_ZWrite", 0);
        perimeterGlass.SetOverrideTag("RenderType", "Transparent");
        perimeterGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        perimeterGlass.renderQueue = (int)RenderQueue.Transparent;

        for (int segment = -1; segment <= 1; segment++)
        {
            AddFirewallPanel(center + new Vector3(5.68f, 0, segment * 1.8f), true, accent);
            AddFirewallPanel(center + new Vector3(1.3f + segment * 2.8f, .48f, 3.43f), false, accent);
        }
    }

    void AddFirewallPanel(Vector3 anchor, bool alongDepth, Color accent)
    {
        float span = alongDepth ? 1.8f : 2.8f;
        Vector3 axis = alongDepth ? Vector3.forward : Vector3.right;
        Vector3 paneSize = alongDepth ? new Vector3(.045f, .72f, span - .05f) : new Vector3(span - .05f, .72f, .045f);
        Renderer pane = Block(worldRoot, "Panel transparente de Firewall", anchor + Vector3.up * 1.04f,
            paneSize, WithOpacity(accent, .23f));
        pane.sharedMaterial = perimeterGlass;
        pane.shadowCastingMode = ShadowCastingMode.Off;

        Vector3 edge = alongDepth ? new Vector3(.055f, .045f, span) : new Vector3(span, .045f, .055f);
        Block(worldRoot, "Guía neón de Firewall", anchor + Vector3.up * 1.42f, edge, accent, glow: true);
        Block(worldRoot, "Guía inferior de Firewall", anchor + Vector3.up * .66f, edge, accent, glow: true);
        Block(worldRoot, "Junta vertical de Firewall", anchor + axis * (span * .49f) + Vector3.up * 1.04f,
            new Vector3(.07f, .78f, .07f), accent, glow: true);
    }

    void BuildWallDisplay(Vector3 anchor, Color accent, float inward)
    {
        Block(worldRoot, "Pantalla de sala", anchor + Vector3.up * 1.38f,
            new Vector3(2.45f, 1.12f, .11f), Color.Lerp(panel, accent, .14f));
        for (int i = 0; i < 5; i++)
        {
            float width = i == 0 ? 2.15f : 1.05f + (i % 3) * .26f;
            Vector3 row = anchor + new Vector3(-1.04f + width / 2, 1.75f - i * .17f, inward * .067f);
            Block(worldRoot, "Lectura de telemetría", row, new Vector3(width, .038f, .021f), accent, glow: true);
        }
    }

    void BuildDatabase(Vector3 center, Color accent)
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector3 tank = center + new Vector3(i * 1.28f, 0, -2.38f);
            Block(worldRoot, "Depósito de datos", tank + Vector3.up * .66f, new Vector3(1.07f, .66f, 1.07f), RoomMetal, PrimitiveType.Cylinder);
            Block(worldRoot, "Anillo del depósito", tank + Vector3.up * .77f, new Vector3(1.10f, .053f, 1.10f), accent, PrimitiveType.Cylinder, true);
            if (i == 0)
            {
                Block(worldRoot, "Cámara luminosa de datos", tank + Vector3.up * .94f,
                    new Vector3(1.11f, .22f, 1.11f), accent, PrimitiveType.Cylinder, true);
                Block(worldRoot, "Anillo superior de contención", tank + Vector3.up * 1.19f,
                    new Vector3(1.14f, .05f, 1.14f), RoomMetal, PrimitiveType.Cylinder);
            }
            Block(worldRoot, "Aro inferior de datos", tank + Vector3.up * .36f, new Vector3(1.1f, .036f, 1.1f), accent, PrimitiveType.Cylinder, true);
            Block(worldRoot, "Núcleo de datos", tank + Vector3.up * 1.34f, new Vector3(.70f, .07f, .70f), accent, PrimitiveType.Cylinder, true);
            RegisterProp(tank, new Vector2(1.10f, 1.10f));
        }
    }

    void BuildRacks(Vector3 center, Color accent, bool authentication)
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector3 rack = center + new Vector3(i * 1.72f, 0, 2.40f);
            Block(worldRoot, "Rack de seguridad", rack + Vector3.up * .77f, new Vector3(1.44f, 1.54f, .70f), RoomMetal);
            Block(worldRoot, "Frontal de rack", rack + new Vector3(0, .76f, -.36f), new Vector3(1.25f, 1.3f, .045f), panel);
            for (int slot = 0; slot < 4; slot++)
            {
                Block(worldRoot, "Servidor", rack + new Vector3(0, .34f + slot * .26f, -.39f), new Vector3(1.08f, .125f, .05f), Grate);
                Block(worldRoot, "Estado del servidor", rack + new Vector3(.39f, .34f + slot * .26f, -.43f), new Vector3(.15f, .055f, .055f), accent, glow: true);
            }
            Vector3 top = rack + Vector3.up * 1.57f;
            if (authentication)
                Block(worldRoot, "Lector de credenciales", top, new Vector3(.52f, .08f, .48f), accent, glow: true);
            else
                Block(worldRoot, "Baliza de firewall", top, new Vector3(1.28f, .08f, .11f), accent, glow: true);
            RegisterProp(rack, new Vector2(1.44f, .85f));
        }
    }

    void BuildPower(Vector3 center, Color accent)
    {
        Block(worldRoot, "Colector de alimentación", center + new Vector3(0, .017f, -1.05f),
            new Vector3(5.2f, .027f, .27f), panel);
        Block(worldRoot, "Canal luminoso del colector", center + new Vector3(0, .034f, -1.05f),
            new Vector3(4.96f, .02f, .04f), accent, glow: true);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 unit = center + new Vector3(i * 1.87f, 0, -2.36f);
            Block(worldRoot, "Módulo de potencia", unit + Vector3.up * .47f, new Vector3(1.44f, .94f, .90f), RoomMetal);
            Block(worldRoot, "Rejilla de potencia", unit + Vector3.up * .96f, new Vector3(1.11f, .055f, .64f), panel);
            Block(worldRoot, "Carga", unit + new Vector3(0, .66f, .46f), new Vector3(.94f, .10f, .055f), accent, glow: true);
            Block(worldRoot, "Canal de alimentación", unit + new Vector3(0, .016f, .99f), new Vector3(.24f, .024f, 1.04f), accent, glow: true);
            for (int cable = -1; cable <= 1; cable++)
            {
                Vector3 run = unit + new Vector3(cable * .25f, .04f, .89f + cable * .06f);
                Block(worldRoot, "Cable de potencia", run, new Vector3(.079f, .055f, .95f), Deck);
                Block(worldRoot, "Toma del cable", run + new Vector3(0, .11f, -.37f),
                    new Vector3(.10f, .21f, .10f), cable == 0 ? accent : RoomMetal);
            }
            RegisterProp(unit, new Vector2(1.44f, .96f));
        }
    }

    void BuildCommandCenter()
    {
        Color trim = new Color(.30f, .66f, .81f);
        Block(worldRoot, "Pasarela este-oeste", Vector3.zero, new Vector3(CrossWidth, .026f, CrossDepth), Grate);
        Block(worldRoot, "Pasarela norte-sur", Vector3.zero, new Vector3(SpineWidth, .030f, SpineDepth), Grate);
        for (int i = -11; i <= 11; i++)
        {
            Block(worldRoot, "Junta de pasarela", new Vector3(i, .023f, 0), new Vector3(.043f, .022f, CrossDepth - .16f), panel);
            if (Mathf.Abs(i) <= 7)
                Block(worldRoot, "Junta de pasarela", new Vector3(0, .027f, i), new Vector3(1.96f, .022f, .043f), panel);
        }

        BuildWalkwayGrate();
        Block(worldRoot, "Zócalo del puesto de mando", new Vector3(0, .035f, 0), new Vector3(3.25f, .075f, 3.25f), Deck, PrimitiveType.Cylinder);
        Block(worldRoot, "Mesa de crisis", new Vector3(0, .39f, 0), new Vector3(TableSize.x, .76f, TableSize.y), RoomMetal);
        Block(worldRoot, "Pantalla del puesto de mando", new Vector3(0, .79f, 0), new Vector3(1.86f, .07f, .91f), panel);
        commandIndicators = new Renderer[Stations.Length];
        for (int i = 0; i < Stations.Length; i++)
            commandIndicators[i] = Block(worldRoot, "Indicador de nodo", new Vector3(-.66f + i * .44f, .835f, 0), new Vector3(.31f, .04f, .52f), Stations[i].accent, glow: true);
        Block(worldRoot, "Soporte del monitor central", new Vector3(0, 1.07f, .35f), new Vector3(.35f, .55f, .19f), RoomMetal);
        Block(worldRoot, "Monitor panorámico", new Vector3(0, 1.46f, .34f), new Vector3(2.25f, .68f, .12f), panel);
        Block(worldRoot, "Cabecera del monitor", new Vector3(0, 1.73f, .268f), new Vector3(2.07f, .037f, .03f), trim, glow: true);
        commandMonitor = new Renderer[Stations.Length];
        for (int i = 0; i < Stations.Length; i++)
            commandMonitor[i] = Block(worldRoot, "Columna del monitor", new Vector3(-.77f + i * .51f, 1.45f, .263f), new Vector3(.31f, .24f, .034f), Stations[i].accent, glow: true);
        Block(worldRoot, "Indicador de reunión", new Vector3(0, .72f, -.69f), new Vector3(1.8f, .11f, .05f), trim, glow: true);

        routeObstacles.Add(RegisterObstacle(MeetingPoint, TableSize));
    }

    void BuildServiceRoutes()
    {
        Color lane = new Color(.45f, .72f, .79f);
        foreach (float side in new[] { -1f, 1f })
        {
            var island = new Vector3(side * 3.7f, 0, 0);
            var footprint = new Vector2(1.70f, 1.34f);
            Block(worldRoot, "Isla de racks", island + Vector3.up * .40f,
                new Vector3(footprint.x, .8f, footprint.y), RoomMetal);
            Block(worldRoot, "Bandeja de fibra", island + Vector3.up * .82f,
                new Vector3(1.44f, .092f, .92f), panel);
            Block(worldRoot, "Borde de mantenimiento", island + Vector3.up * .87f,
                new Vector3(1.15f, .038f, .085f), lane, glow: true);
            routeObstacles.Add(RegisterObstacle(MeetingPoint + new Vector2(island.x * MapUnitsPerMeter, 0), footprint));

        }

        const float clearance = 8f;
        foreach (Rect obstacle in routeObstacles)
        {
            routeCorners.Add(new Vector2(obstacle.xMin - clearance, obstacle.yMin - clearance));
            routeCorners.Add(new Vector2(obstacle.xMax + clearance, obstacle.yMin - clearance));
            routeCorners.Add(new Vector2(obstacle.xMin - clearance, obstacle.yMax + clearance));
            routeCorners.Add(new Vector2(obstacle.xMax + clearance, obstacle.yMax + clearance));
        }
        foreach (var station in Stations)
        {
            float inner = Mathf.Sign(station.position.y - MeetingPoint.y);
            routeCorners.Add(new Vector2(station.position.x, MeetingPoint.y + inner * 56f));
        }
        routeLinks = new float[routeCorners.Count, routeCorners.Count];
        for (int i = 0; i < routeCorners.Count; i++)
        for (int j = 0; j < routeCorners.Count; j++)
            routeLinks[i, j] = RouteBlocked(routeCorners[i], routeCorners[j])
                ? float.PositiveInfinity : Vector2.Distance(routeCorners[i], routeCorners[j]);
    }

    void BuildWalkwayGrate()
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int x = -58; x <= 58; x++)
        {
            for (int z = -35; z <= 35; z++)
            {
                if (Mathf.Abs(x) > 4 && Mathf.Abs(z) > 7) continue;
                if (Mathf.Abs(x) <= 7 && Mathf.Abs(z) <= 7) continue;
                float left = x * .2f - .06f;
                float bottom = z * .2f - .06f;
                int index = vertices.Count;
                vertices.Add(new Vector3(left, .018f, bottom));
                vertices.Add(new Vector3(left, .018f, bottom + .12f));
                vertices.Add(new Vector3(left + .12f, .018f, bottom + .12f));
                vertices.Add(new Vector3(left + .12f, .018f, bottom));
                indices.Add(index);
                indices.Add(index + 1);
                indices.Add(index + 2);
                indices.Add(index);
                indices.Add(index + 2);
                indices.Add(index + 3);
            }
        }

        walkwayGrate = new Mesh { name = "Perforaciones de pasarela" };
        walkwayGrate.SetVertices(vertices);
        walkwayGrate.SetTriangles(indices, 0);
        walkwayGrate.RecalculateNormals();
        GameObject grate = new GameObject(walkwayGrate.name);
        grate.transform.SetParent(worldRoot, false);
        grate.AddComponent<MeshFilter>().sharedMesh = walkwayGrate;
        MeshRenderer renderer = grate.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = worldMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        SetModelColor(renderer, panel);
    }

    Renderer BuildConsole(Vector3 position, Node node)
    {
        Block(roundRoot, "Consola " + node.name, position + Vector3.up * .41f,
            new Vector3(ConsoleSize.x, .82f, ConsoleSize.y), RoomMetal);
        Block(roundRoot, "Marco de pantalla", position + Vector3.up * .84f, new Vector3(1.37f, .14f, .79f), panel);
        return Block(roundRoot, "Pantalla " + node.name, position + Vector3.up * .927f,
            new Vector3(1.16f, .054f, .55f), node.color, glow: true);
    }

    void RegisterProp(Vector3 world, Vector2 size)
    {
        RegisterObstacle(new Vector2(world.x * MapUnitsPerMeter + MapW / 2,
            MapH / 2 - world.z * MapUnitsPerMeter), size);
    }

    Rect RegisterObstacle(Vector2 center, Vector2 size)
    {
        Vector2 padded = size * MapUnitsPerMeter / 2 + Vector2.one * AgentRadius;
        var bounds = Rect.MinMaxRect(center.x - padded.x, center.y - padded.y, center.x + padded.x, center.y + padded.y);
        mapObstacles.Add(bounds);
        return bounds;
    }

    Vector2 MoveOnMap(Vector2 position, Vector2 delta)
    {
        var horizontal = new Vector2(Mathf.Clamp(position.x + delta.x, 35, MapW - 35), position.y);
        if (CanStand(horizontal)) position = horizontal;
        var vertical = new Vector2(position.x, Mathf.Clamp(position.y + delta.y, 48, MapH - 48));
        return CanStand(vertical) ? vertical : position;
    }

    bool CanStand(Vector2 position)
    {
        if (!InsideWalkableDeck(position)) return false;
        foreach (Rect obstacle in mapObstacles)
            if (obstacle.Contains(position)) return false;
        return true;
    }

    static bool InsideWalkableDeck(Vector2 position)
    {
        float x = Mathf.Abs(position.x - MeetingPoint.x) / MapUnitsPerMeter;
        float z = Mathf.Abs(position.y - MeetingPoint.y) / MapUnitsPerMeter;
        const float inset = .13f;
        if ((x <= CrossWidth / 2 - inset && z <= CrossDepth / 2 - inset) ||
            (x <= SpineWidth / 2 - inset && z <= SpineDepth / 2 - inset))
            return true;

        foreach (var station in Stations)
        {
            Vector2 local = (position - station.position) / MapUnitsPerMeter;
            if (Mathf.Abs(local.x) <= RoomWidth / 2 - inset && Mathf.Abs(local.y) <= RoomDepth / 2 - inset)
                return true;
        }
        return false;
    }

    Vector2 BotDestination(Vector2 start, Vector2 goal)
    {
        if (!RouteBlocked(start, goal)) return goal;
        int count = routeCorners.Count;
        Span<float> remaining = stackalloc float[count];
        Span<bool> settled = stackalloc bool[count];
        settled.Clear();
        for (int i = 0; i < count; i++)
            remaining[i] = RouteBlocked(routeCorners[i], goal)
                ? float.PositiveInfinity : Vector2.Distance(routeCorners[i], goal);

        for (int pass = 0; pass < count; pass++)
        {
            int nearest = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (settled[i] || remaining[i] >= distance) continue;
                nearest = i;
                distance = remaining[i];
            }
            if (nearest < 0) break;
            settled[nearest] = true;
            for (int i = 0; i < count; i++)
                remaining[i] = Mathf.Min(remaining[i], distance + routeLinks[nearest, i]);
        }

        Vector2 best = goal;
        float shortest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            Vector2 corner = routeCorners[i];
            float approach = Vector2.Distance(start, corner);
            if (approach < 1f || approach + remaining[i] >= shortest || RouteBlocked(start, corner)) continue;
            best = corner;
            shortest = approach + remaining[i];
        }
        return best;
    }

    bool RouteBlocked(Vector2 start, Vector2 goal)
    {
        Vector2 direction = goal - start;
        float length = direction.magnitude;
        if (length < .001f) return false;
        int samples = Mathf.CeilToInt(length / 5f);
        for (int i = 1; i <= samples; i++)
            if (!InsideWalkableDeck(Vector2.Lerp(start, goal, (float)i / samples))) return true;

        var ray = new Ray(start, direction / length);
        foreach (Rect obstacle in routeObstacles)
        {
            var bounds = new Bounds(obstacle.center, new Vector3(obstacle.width, obstacle.height, 1));
            if (bounds.IntersectRay(ray, out float distance) && distance < length)
                return true;
        }
        return false;
    }
}