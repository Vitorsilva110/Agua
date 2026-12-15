using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WaterDemoBuilder : EditorWindow
{
    private Material waterMaterial;

    [MenuItem("Agua Procedural/Criar Cena de Demonstracao")]
    private static void OpenWindow()
    {
        GetWindow<WaterDemoBuilder>("Cena de Agua");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Cena de teste da agua procedural", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Crie primeiro o Shader Graph e o Material da agua. Arraste o material para o campo abaixo e clique no botao.",
            MessageType.Info);

        waterMaterial = (Material)EditorGUILayout.ObjectField(
            "Material da agua", waterMaterial, typeof(Material), false);

        GUILayout.Space(8);
        using (new EditorGUI.DisabledScope(waterMaterial == null))
        {
            if (GUILayout.Button("CRIAR CENA DE TESTE", GUILayout.Height(34)))
                BuildScene();
        }
    }

    private void BuildScene()
    {
        EnsureFolder("Assets/AguaProcedural/Scenes");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material floorMat = MakeMaterial("Piso", new Color(0.22f, 0.27f, 0.29f));
        Material wallMat = MakeMaterial("Borda da piscina", new Color(0.36f, 0.42f, 0.44f));
        Material rockMat = MakeMaterial("Pedra", new Color(0.30f, 0.32f, 0.34f));
        Material columnMat = MakeMaterial("Coluna", new Color(0.69f, 0.61f, 0.43f));

        // Fundo e bordas da piscina.
        CreateCube("Fundo da piscina", new Vector3(0f, -1.35f, 0f), new Vector3(13.2f, 0.5f, 13.2f), floorMat);
        CreateCube("Borda Norte", new Vector3(0f, -0.35f, 6.35f), new Vector3(13.2f, 1.6f, 0.5f), wallMat);
        CreateCube("Borda Sul", new Vector3(0f, -0.35f, -6.35f), new Vector3(13.2f, 1.6f, 0.5f), wallMat);
        CreateCube("Borda Leste", new Vector3(6.35f, -0.35f, 0f), new Vector3(0.5f, 1.6f, 12.2f), wallMat);
        CreateCube("Borda Oeste", new Vector3(-6.35f, -0.35f, 0f), new Vector3(0.5f, 1.6f, 12.2f), wallMat);

        // Plano subdividido: a malha densa permite deslocar os vertices e formar ondas.
        GameObject water = new GameObject("AGUA - Shader Graph");
        MeshFilter filter = water.AddComponent<MeshFilter>();
        MeshRenderer renderer = water.AddComponent<MeshRenderer>();
        filter.sharedMesh = CreateGridMesh(120, 12f);
        renderer.sharedMaterial = waterMaterial;
        water.transform.position = Vector3.zero;
        water.isStatic = false;

        // Objetos opacos parcialmente submersos para demonstrar a espuma de intersecao.
        CreateCube("Pilar dentro da agua", new Vector3(-2.25f, -0.15f, 0.2f), new Vector3(1.15f, 1.8f, 1.15f), columnMat);

        GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = "Rocha parcialmente submersa";
        rock.transform.position = new Vector3(2.0f, -0.12f, 1.15f);
        rock.transform.localScale = new Vector3(1.55f, 0.95f, 1.25f);
        rock.GetComponent<Renderer>().sharedMaterial = rockMat;

        CreateCube("Bloco raso", new Vector3(0.45f, -0.62f, -2.35f), new Vector3(1.3f, 0.65f, 1.1f), wallMat);

        // Iluminacao e camera para visualizar a agua em jogo.
        GameObject lightObject = new GameObject("Luz Direcional");
        Light sun = lightObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.35f;
        lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 52f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.backgroundColor = new Color(0.48f, 0.66f, 0.76f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.transform.position = new Vector3(11.5f, 10.5f, -14.0f);
        cameraObject.transform.LookAt(new Vector3(0f, -0.35f, 0f));

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.56f);
        RenderSettings.fog = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/AguaProcedural/Scenes/AguaDemo.unity");
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = water;

        EditorUtility.DisplayDialog(
            "Cena criada",
            "A cena AguaDemo foi criada. Ative Opaque Texture e Depth Texture no URP/Camera e pressione Play.",
            "OK");
    }

    private static Mesh CreateGridMesh(int subdivisions, float size)
    {
        int side = subdivisions + 1;
        Vector3[] vertices = new Vector3[side * side];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[subdivisions * subdivisions * 6];

        int vertexIndex = 0;
        for (int z = 0; z < side; z++)
        {
            for (int x = 0; x < side; x++)
            {
                float u = (float)x / subdivisions;
                float v = (float)z / subdivisions;
                vertices[vertexIndex] = new Vector3((u - 0.5f) * size, 0f, (v - 0.5f) * size);
                uvs[vertexIndex] = new Vector2(u, v);
                vertexIndex++;
            }
        }

        int tri = 0;
        for (int z = 0; z < subdivisions; z++)
        {
            for (int x = 0; x < subdivisions; x++)
            {
                int a = z * side + x;
                int b = a + 1;
                int c = a + side;
                int d = c + 1;

                // Ordem dos indices voltada para cima (+Y).
                triangles[tri++] = a;
                triangles[tri++] = c;
                triangles[tri++] = b;
                triangles[tri++] = b;
                triangles[tri++] = c;
                triangles[tri++] = d;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Malha de agua subdividida 120x120";
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static GameObject CreateCube(string objectName, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static Material MakeMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.name = materialName;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
