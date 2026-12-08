using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Monta l'audio nelle scene, come <see cref="CostruttoreHud"/>: la <see cref="BancaAudio"/> dai file di
    /// Assets/OmbreDiBologna/Audio, <see cref="AudioLucio"/> su Lucio, campane, ambienti e musica sulla scena (o solo la
    /// musica nel menu). <see cref="Prepara"/> riapplica le impostazioni di import (<see cref="ImportazioneAudio"/>) ed è la
    /// prima cosa che i builder chiamano, prima di leggere le configurazioni. Lo chiamano i costruttori prima del salvataggio.
    /// </summary>
    public static class CostruttoreAudio
    {
        static BancaAudio banca;

        /// <summary>Riapplica le impostazioni di import a tutti i suoni e svuota la banca in memoria.</summary>
        public static void Prepara()
        {
            banca = null;
            var guid = AssetDatabase.FindAssets("t:AudioClip", new[] { ImportazioneAudio.Radice });
            foreach (var percorso in guid.Select(AssetDatabase.GUIDToAssetPath))
                AssetDatabase.ImportAsset(percorso, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>I clip del gioco, caricati una volta per costruzione.</summary>
        public static BancaAudio Banca()
        {
            if (banca != null) return banca;
            banca = new BancaAudio
            {
                PassiPietra = ConPrefisso(ImportazioneAudio.Effetti, "Passo_Pietra_"),
                PassiTerra = ConPrefisso(ImportazioneAudio.Effetti, "Passo_Terra_"),
                Atterraggio = Uno(ImportazioneAudio.Effetti, "CadutaCorpo_1"),
                CadutaCorpo = Uno(ImportazioneAudio.Effetti, "CadutaCorpo_2"),
                Tuffo = Uno(ImportazioneAudio.Effetti, "Tuffo_1"),
                Colpi = ConPrefisso(ImportazioneAudio.Effetti, "Colpo_"),
                Spade = ConPrefisso(ImportazioneAudio.Effetti, "Spada_Cozzo_"),
                ColtelloEstratto = ConPrefisso(ImportazioneAudio.Effetti, "Coltello_Estratto_"),
                ColtelloColpo = ConPrefisso(ImportazioneAudio.Effetti, "Coltello_Colpo_"),
                FruscioMantello = Uno(ImportazioneAudio.Effetti, "Fruscio_Mantello_1"),
                Fumo = Uno(ImportazioneAudio.Effetti, "Fumo_Sbuffo"),
                Rampino = Uno(ImportazioneAudio.Effetti, "Rampino_Appiglio"),
                Monete = ConPrefisso(ImportazioneAudio.Effetti, "Monete_"),
                CampanaOra = Uno(ImportazioneAudio.Effetti, "Campana_Ora"),
                CampanaLontana = Uno(ImportazioneAudio.Effetti, "Campana_Lontana"),
                FollaMercato = Uno(ImportazioneAudio.Ambienti, "Folla_Mercato"),
                AcquaFiume = Uno(ImportazioneAudio.Ambienti, "Acqua_Fiume"),
                MulinoRuota = Uno(ImportazioneAudio.Ambienti, "Mulino_Ruota"),
                GrilliNotte = Uno(ImportazioneAudio.Ambienti, "Grilli_Notte"),
                MusicaMenu = Uno(ImportazioneAudio.Musica, "Musica_Menu_ElGrillo"),
                MusicaEsplorazione = Uno(ImportazioneAudio.Musica, "Musica_Esplorazione_Tmeiskin"),
                MusicaNotte = Uno(ImportazioneAudio.Musica, "Musica_Notte_Pavana"),
                MusicaCaccia = Uno(ImportazioneAudio.Musica, "Musica_Caccia_Saltarello"),
            };
            return banca;
        }

        /// <summary>
        /// Audio di una scena di gioco: Lucio con i suoi effetti, le campane sulla torre, gli ambienti della città e la
        /// musica. <paramref name="campanile"/> è dove sta la sorgente delle campane (cima di San Petronio), <paramref name="mulini"/>
        /// i centri delle ruote dei mulini per la voce dell'acqua.
        /// </summary>
        public static void PerLucio(Transform radice, GameObject lucio, Vector3 campanile, IReadOnlyList<Vector3> mulini)
        {
            var config = AssetGenerati.Configurazione<ConfigAudio>("ConfigAudio");
            var banco = Banca();
            AssicuraAscoltatore();
            var audio = lucio.AddComponent<AudioLucio>();
            audio.Imposta(config, banco);
            var gruppo = new GameObject("Audio").transform;
            gruppo.SetParent(radice, false);
            var campane = Nuovo<CampaneCitta>("Campane", gruppo);
            campane.transform.position = campanile;
            campane.Imposta(config, banco);
            Nuovo<AmbientiCitta>("Ambienti", gruppo).Imposta(config, banco, mulini?.ToArray() ?? Array.Empty<Vector3>());
            Nuovo<MusicaGioco>("Musica", gruppo).Imposta(config, banco, false);
        }

        /// <summary>Nel menu principale basta la musica (El Grillo), a due dimensioni come nella scena di gioco.</summary>
        public static void PerMenu(Transform radice)
        {
            var config = AssetGenerati.Configurazione<ConfigAudio>("ConfigAudio");
            AssicuraAscoltatore();
            Nuovo<MusicaGioco>("Musica", radice).Imposta(config, Banca(), true);
        }

        static T Nuovo<T>(string nome, Transform genitore) where T : Component
        {
            var oggetto = new GameObject(nome);
            oggetto.transform.SetParent(genitore, false);
            return oggetto.AddComponent<T>();
        }

        /// <summary>Un AudioListener solo per scena: ce l'ha già la telecamera di Lucio, nel menu manca.</summary>
        static void AssicuraAscoltatore()
        {
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() != null) return;
            var telecamera = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (telecamera == null) throw new InvalidOperationException("Nessuna telecamera per l'AudioListener.");
            telecamera.gameObject.AddComponent<AudioListener>();
        }

        static AudioClip Uno(string cartella, string nome) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"{cartella}{nome}.ogg");

        /// <summary>I clip il cui nome comincia per il prefisso (Passo_Pietra_00...), in ordine di nome.</summary>
        static AudioClip[] ConPrefisso(string cartella, string prefisso)
        {
            var percorsi = AssetDatabase.FindAssets("t:AudioClip", new[] { cartella })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileNameWithoutExtension(p).StartsWith(prefisso, StringComparison.Ordinal))
                .OrderBy(p => p, StringComparer.Ordinal);
            return percorsi.Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p)).Where(c => c != null).ToArray();
        }
    }
}
