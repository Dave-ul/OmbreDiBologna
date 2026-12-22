using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mette una figura nella posa di una clip passando per l'Animator, come nel gioco e senza movimento di radice.
    /// <c>AnimationClip.SampleAnimation</c> non va bene: sulle clip umanoidi degli FBX gira la figura di 180 gradi e tiene lo
    /// spostamento che il gioco toglie, quindi misure e foto non corrispondono a quello che si vede giocando.
    /// </summary>
    public sealed class CampioneAnimazione : IDisposable
    {
        readonly PlayableGraph grafo;
        readonly AnimationPlayableOutput uscita;
        readonly Dictionary<string, Transform> ossa = new Dictionary<string, Transform>(StringComparer.Ordinal);
        AnimationClipPlayable corrente;
        AnimationClip clip;

        public GameObject Figura { get; }
        public Animator Animatore { get; }

        public CampioneAnimazione(GameObject figura)
        {
            Figura = figura;
            Animatore = figura.GetComponentInChildren<Animator>();
            if (Animatore == null) throw new InvalidOperationException($"{figura.name} non ha un Animator.");
            Animatore.applyRootMotion = false;
            Animatore.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var t in figura.GetComponentsInChildren<Transform>(true)) ossa.TryAdd(t.name, t);
            grafo = PlayableGraph.Create("CampioneAnimazione");
            grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            uscita = AnimationPlayableOutput.Create(grafo, "Figura", Animatore);
        }

        public Transform Osso(string nome) =>
            ossa.TryGetValue(nome, out var osso) ? osso : throw new InvalidOperationException($"{Figura.name} non ha l'osso {nome}.");

        public void Metti(AnimationClip nuova, float tempo)
        {
            if (nuova != clip)
            {
                if (corrente.IsValid()) corrente.Destroy();
                corrente = AnimationClipPlayable.Create(grafo, nuova);
                corrente.SetApplyFootIK(false);
                uscita.SetSourcePlayable(corrente);
                clip = nuova;
            }
            corrente.SetTime(tempo);
            grafo.Evaluate(0f);
        }

        public void Dispose()
        {
            if (grafo.IsValid()) grafo.Destroy();
        }
    }
}
