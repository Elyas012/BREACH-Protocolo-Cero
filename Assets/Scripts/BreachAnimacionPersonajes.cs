// Codigo conservado del prototipo 2D; la version 3D usa sus propias implementaciones.
#if BREACH_PROTOTIPO_2D
using UnityEngine;

public partial class BreachGame
{
    readonly GameObject[] prefabsAnimados = new GameObject[6];
    readonly Animator[] animadoresActivos = new Animator[6];
    readonly string[] estadosAnimados = new string[6];
    float siguienteBusquedaAnimadores;
    bool presentacionAnimada;

    void LateUpdate()
    {
        bool mostrar=(phase==Phase.Playing || phase==Phase.Task || phase==Phase.Meeting) && player!=null && PrepararVistaSala();
        if (!mostrar) { OcultarAnimadores(); return; }
        if (Time.unscaledTime>=siguienteBusquedaAnimadores) {
            siguienteBusquedaAnimadores=Time.unscaledTime+2;
            for(int i=0;i<prefabsAnimados.Length;i++) if(prefabsAnimados[i]==null) prefabsAnimados[i]=Resources.Load<GameObject>("PersonajesAnimados/Operador_"+i);
        }
        presentacionAnimada=true;
        for(int i=0;i<actors.Count && i<animadoresActivos.Length;i++) {
            Actor actor=actors[i];
            bool visible=!actor.expulsado && actor.sala==player.sala && (actor.alive || actor==player);
            if (!visible) { if(animadoresActivos[i]!=null) animadoresActivos[i].gameObject.SetActive(false); continue; }
            int apariencia=i==0 && spoofTime>0 && identidadSuplantada>=0 ? identidadSuplantada : i;
            GameObject prefab=prefabsAnimados[apariencia];
            if(prefab==null) { if(animadoresActivos[i]!=null) animadoresActivos[i].gameObject.SetActive(false); continue; }
            Animator fuente=prefab.GetComponent<Animator>();
            if(fuente==null || fuente.runtimeAnimatorController==null) continue;
            if(animadoresActivos[i]==null) {
                GameObject instancia=Instantiate(prefab,transform);
                instancia.name="Personaje animado - "+actor.name;
                animadoresActivos[i]=instancia.GetComponent<Animator>();
                estadosAnimados[i]=null;
            }
            Animator animator=animadoresActivos[i];
            if (!animator.gameObject.activeSelf) { animator.gameObject.SetActive(true); estadosAnimados[i]=null; }
            animator.transform.position=new Vector3((actor.pos.x-500f)/100f,(310f-actor.pos.y)/100f,0);
            if(animator.runtimeAnimatorController!=fuente.runtimeAnimatorController) { animator.runtimeAnimatorController=fuente.runtimeAnimatorController; estadosAnimados[i]=null; }
            string estado=!actor.alive ? "Fantasma" : actor==player && phase==Phase.Task ? "Interactuar" : actor.caminandoHasta>Time.time ? new[]{"Abajo","Izquierda","Derecha","Arriba"}[Mathf.Clamp(actor.direccion,0,3)] : "Reposo";
            if(estadosAnimados[i]!=estado) { animator.Play(estado,0,0); estadosAnimados[i]=estado; }
        }
    }

    bool TienePersonajeAnimado(int indice)
    {
        return presentacionAnimada && indice>=0 && indice<animadoresActivos.Length && animadoresActivos[indice]!=null && animadoresActivos[indice].gameObject.activeInHierarchy;
    }

    void OcultarAnimadores()
    {
        presentacionAnimada=false;
        for(int i=0;i<animadoresActivos.Length;i++) if(animadoresActivos[i]!=null) animadoresActivos[i].gameObject.SetActive(false);
    }
}
#endif
