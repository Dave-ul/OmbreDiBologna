using System;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Una figura messa nell'origine per misurarla o scriverci le pose, tolta alla fine.</summary>
    public sealed class FiguraDiProva : IDisposable
    {
        public GameObject Oggetto { get; }

        public FiguraDiProva(RuoloFigura ruolo)
        {
            Oggetto = CostruttoreFigure.Istanzia(ruolo, 0);
            Oggetto.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void Dispose() => UnityEngine.Object.DestroyImmediate(Oggetto);
    }
}
