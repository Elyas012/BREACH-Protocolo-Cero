using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Construye assets editables sin sobrescribir las modificaciones del usuario.
public static class BreachConstructorAnimaciones
{
    const string Raiz = "Assets/BREACH_Protocolo_Cero_Assets_2D/01_Personajes/";
    const string Carpeta = "Assets/Animaciones/Breach";
    const string Prefabs = "Assets/Resources/PersonajesAnimados";
    static readonly string[] Personajes = { "soc_cyan", "engineer_blue", "admin_green", "auditor_yellow", "iam_purple", "blackhat_red" };
    static readonly string[] Estados = { "Reposo", "Abajo", "Izquierda", "Derecha", "Arriba", "Fantasma", "Interactuar" };

    [InitializeOnLoadMethod]
    static void Programar() { EditorApplication.delayCall += GenerarSiFaltan; }

    static void GenerarSiFaltan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Generar(false);
    }

    [MenuItem("BREACH/Preparar animaciones de personajes")]
    public static void PrepararManualmente() { Generar(true); }

    static void CrearCarpeta(string ruta)
    {
        string[] partes = ruta.Split('/');
        string actual = partes[0];
        for (int i=1; i<partes.Length; i++) {
            string siguiente=actual+"/"+partes[i];
            if (!AssetDatabase.IsValidFolder(siguiente)) AssetDatabase.CreateFolder(actual,partes[i]);
            actual=siguiente;
        }
    }

    static Sprite[] CargarSprites(string ruta)
    {
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>()
            .OrderBy(s => { int p=s.name.LastIndexOf('_'); return p>=0 && int.TryParse(s.name.Substring(p+1),out int n) ? n : 0; }).ToArray();
    }

    static AnimationClip ObtenerClip(string ruta, string nombre, Sprite[] sprites, bool repetir)
    {
        AnimationClip clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if (clip != null) return clip;
        clip=new AnimationClip { name=nombre, frameRate=7 };
        var claves=new ObjectReferenceKeyframe[sprites.Length+1];
        for(int i=0;i<sprites.Length;i++) claves[i]=new ObjectReferenceKeyframe { time=i/7f, value=sprites[i] };
        claves[sprites.Length]=new ObjectReferenceKeyframe { time=sprites.Length/7f, value=sprites[repetir ? 0 : sprites.Length-1] };
        var binding=EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip,binding,claves);
        var ajustes=AnimationUtility.GetAnimationClipSettings(clip); ajustes.loopTime=repetir;
        AnimationUtility.SetAnimationClipSettings(clip,ajustes);
        AssetDatabase.CreateAsset(clip,ruta);
        return clip;
    }

    static void Generar(bool avisar)
    {
        CrearCarpeta(Carpeta); CrearCarpeta(Prefabs);
        int creados=0, incompletos=0;
        for(int i=0;i<Personajes.Length;i++) {
            string nombre=Personajes[i], origen=Raiz+nombre+"/", destino=Carpeta+"/"+nombre;
            string rutaPrefab=Prefabs+"/Operador_"+i+".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab)!=null) continue;
            Sprite[] caminar=CargarSprites(origen+"caminar_4_direcciones_4_frames.png");
            Sprite[] reposo=CargarSprites(origen+"idle.png");
            Sprite[] fantasma=CargarSprites(origen+"ghost.png");
            Sprite[] interactuar=CargarSprites(origen+"interact.png");
            if(caminar.Length<16 || reposo.Length==0 || fantasma.Length==0 || interactuar.Length==0) { incompletos++; continue; }
            CrearCarpeta(destino);
            var clips=new AnimationClip[Estados.Length];
            clips[0]=ObtenerClip(destino+"/Reposo.anim","Reposo",new[]{reposo[0]},true);
            for(int direccion=0;direccion<4;direccion++) clips[direccion+1]=ObtenerClip(destino+"/"+Estados[direccion+1]+".anim",Estados[direccion+1],caminar.Skip(direccion*4).Take(4).ToArray(),true);
            clips[5]=ObtenerClip(destino+"/Fantasma.anim","Fantasma",new[]{fantasma[0]},true);
            clips[6]=ObtenerClip(destino+"/Interactuar.anim","Interactuar",new[]{interactuar[0]},true);
            string rutaControlador=destino+"/Personaje.controller";
            AnimatorController controlador=AssetDatabase.LoadAssetAtPath<AnimatorController>(rutaControlador);
            if (controlador==null) {
                controlador=AnimatorController.CreateAnimatorControllerAtPath(rutaControlador);
                AnimatorStateMachine maquina=controlador.layers[0].stateMachine;
                for(int j=0;j<Estados.Length;j++) {
                    AnimatorState estado=maquina.AddState(Estados[j],new Vector3(240+(j%2)*220,80+(j/2)*75,0));
                    estado.motion=clips[j]; if(j==0) maquina.defaultState=estado;
                }
                EditorUtility.SetDirty(controlador);
            }
            var objeto=new GameObject("Operador_"+i);
            try {
                var renderer=objeto.AddComponent<SpriteRenderer>(); renderer.sprite=reposo[0]; renderer.sortingOrder=10;
                var animator=objeto.AddComponent<Animator>(); animator.runtimeAnimatorController=controlador; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                objeto.transform.localScale=Vector3.one*.55f;
                PrefabUtility.SaveAsPrefabAsset(objeto,rutaPrefab);
            } finally { UnityEngine.Object.DestroyImmediate(objeto); }
            creados++;
        }
        if(creados>0) { AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("BREACH: animadores y prefabs creados: "+creados); }
        if(incompletos>0) Debug.LogWarning("BREACH: hay "+incompletos+" personajes cuyos sprites no se han importado. Usa BREACH > Preparar animaciones de personajes cuando termine la importacion.");
        else if(avisar) Debug.Log("BREACH: los prefabs y animaciones estan preparados.");
    }
}
