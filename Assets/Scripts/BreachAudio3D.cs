using UnityEngine;

public partial class BreachGame
{
    BreachRecursos recursosAudio;
    AudioSource reproductorAudio;

    void PrepararAudio()
    {
        recursosAudio = Resources.Load<BreachRecursos>("BreachRecursos");
        reproductorAudio = gameObject.AddComponent<AudioSource>();
        reproductorAudio.playOnAwake = false;
        reproductorAudio.spatialBlend = 0;
    }

    void ReproducirSonido(int indice)
    {
        if (recursosAudio == null || recursosAudio.sonidos == null || reproductorAudio == null || indice < 0 || indice >= recursosAudio.sonidos.Length) return;
        AudioClip clip = recursosAudio.sonidos[indice];
        if (clip != null) reproductorAudio.PlayOneShot(clip, .6f);
    }
}
