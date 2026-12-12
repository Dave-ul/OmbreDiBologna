using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge a ogni fotogramma i contatori di rendering e memoria del profilo con <see cref="ProfilerRecorder"/>, sottile:
    /// la finestra, le medie, i massimi e le righe stanno in <see cref="FinestraContatori"/> e <see cref="RigaContatori"/>.
    /// La categoria di ogni contatore si cerca tra quelle che Unity dichiara disponibili, così il nome basta; un contatore
    /// che non c'è (o un recorder non valido, o lo sviluppo spento) resta NaN, cioè <c>nd</c>, e non fa eccezione. La
    /// memoria totale e riservata hanno il ripiego delle API di <see cref="Profiler"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LettoreContatori : MonoBehaviour
    {
        /// <summary>Il contatore del tempo GPU, che non fa parte dei contatori del profilo: serve alla prova se FrameTimingManager tace.</summary>
        public const string NomeTempoGpu = "GPU Frame Time";

        readonly ProfilerRecorder[] recorders = new ProfilerRecorder[ContatoriProfilo.Definizioni.Count];
        readonly Dictionary<string, ProfilerCategory> categorie = new(StringComparer.Ordinal);
        ProfilerRecorder tempoGpu;

        /// <summary>Vero se almeno un contatore si legge: se no la misura non ha niente da dire.</summary>
        public bool QualcheContatore
        {
            get
            {
                foreach (var recorder in recorders)
                    if (recorder.Valid) return true;
                // Anche senza recorder la memoria totale si legge dalle API: non è "nessun contatore".
                return Profiler.GetTotalAllocatedMemoryLong() > 0;
            }
        }

        void OnEnable() => Apri();

        void OnDisable() => Chiudi();

        void OnDestroy() => Chiudi();

        /// <summary>
        /// Il tempo GPU dell'ultimo fotogramma in millisecondi dal contatore «GPU Frame Time», NaN se non c'è o se segna
        /// zero (un fotogramma disegnato non costa zero: il contatore non sta misurando). Il profiler lo dà in
        /// nanosecondi: qui si converte, così è confrontabile con i tempi di FrameTimingManager.
        /// </summary>
        public double TempoGpuMs
        {
            get
            {
                if (!tempoGpu.Valid || tempoGpu.Count == 0) return double.NaN;
                double valore = tempoGpu.LastValue;
                if (tempoGpu.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds) valore /= 1000000.0;
                return valore > 0.0 ? valore : double.NaN;
            }
        }

        /// <summary>Vero se il tempo GPU si legge dal contatore (FrameTimingManager a parte).</summary>
        public bool HaTempoGpu => tempoGpu.Valid;

        /// <summary>I valori del fotogramma, nell'ordine di <see cref="ContatoreProfilo"/>; NaN dove non c'è.</summary>
        public double[] Misure()
        {
            var valori = new double[recorders.Length];
            for (var i = 0; i < valori.Length; i++) valori[i] = Leggi(i);
            return valori;
        }

        void Apri()
        {
            RaccogliCategorie();
            for (var i = 0; i < recorders.Length; i++)
            {
                if (recorders[i].Valid) continue;
                recorders[i] = ApriContatore(ContatoriProfilo.Nomi[i]);
            }
            if (!tempoGpu.Valid) tempoGpu = ApriContatore(NomeTempoGpu);
        }

        void Chiudi()
        {
            for (var i = 0; i < recorders.Length; i++)
            {
                if (recorders[i].Valid) recorders[i].Dispose();
                recorders[i] = default;
            }
            if (tempoGpu.Valid) tempoGpu.Dispose();
            tempoGpu = default;
        }

        /// <summary>Il nome di ogni contatore che Unity offre, con la sua categoria: così non serve indovinarla.</summary>
        void RaccogliCategorie()
        {
            categorie.Clear();
            try
            {
                var elenco = new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(elenco);
                foreach (var handle in elenco)
                {
                    if (!handle.Valid) continue;
                    var descrizione = ProfilerRecorderHandle.GetDescription(handle);
                    if (string.IsNullOrEmpty(descrizione.Name)) continue;
                    categorie[descrizione.Name] = descrizione.Category;
                }
            }
            catch (Exception)
            {
                // Senza l'elenco restano solo il ripiego della memoria e i "nd": la misura non deve cadere.
            }
        }

        ProfilerRecorder ApriContatore(string nome)
        {
            if (!categorie.TryGetValue(nome, out var categoria)) return default;
            try
            {
                return ProfilerRecorder.StartNew(categoria, nome);
            }
            catch (Exception)
            {
                return default;
            }
        }

        double Leggi(int indice)
        {
            var recorder = recorders[indice];
            if (recorder.Valid && recorder.Count > 0) return recorder.LastValue;
            return Sorgente(indice);
        }

        /// <summary>Il ripiego per la memoria totale e riservata, che Unity dà anche senza recorder.</summary>
        static double Sorgente(int indice)
        {
            if ((ContatoreProfilo)indice == ContatoreProfilo.Memoria) return Profiler.GetTotalAllocatedMemoryLong();
            if ((ContatoreProfilo)indice == ContatoreProfilo.MemoriaRiservata) return Profiler.GetTotalReservedMemoryLong();
            return double.NaN;
        }
    }
}
