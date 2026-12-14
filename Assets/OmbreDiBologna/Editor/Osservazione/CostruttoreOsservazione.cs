using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le torri di osservazione di Dati/osservazione-1506.tsv e la mappa dei punti d'interesse, nella scena comune. Ogni torre
    /// marcata (un luogo o una torre posata in un isolato, campanili compresi) diventa un oggetto sulla sua cima con il pennone e
    /// il drappo; i punti d'interesse sono luoghi, porte, torresotti, torri, campanili e conventi.
    /// </summary>
    public static class CostruttoreOsservazione
    {
        const string FileOsservatori = "Assets/OmbreDiBologna/Dati/osservazione-1506.tsv";
        const float SpessoreDrappo = 0.03f;

        public sealed class Ingressi
        {
            public IReadOnlyList<CostruttoreLuoghi.Posato> Luoghi;
            public CittaStorica Disposta;
            public IReadOnlyList<PortaPosata> Porte;
            public IReadOnlyList<ConventoSullaPianta> Conventi;
            public ISet<string> Campanili;
        }

        public static string Costruisci(Transform radice, Ingressi ingressi, ConfigOsservazione config, Material legno, OsservatoreLucio osservatore)
        {
            var cime = Cime(ingressi, config);
            var punti = Punti(ingressi);
            PuntoInteresse.TuttiDiversi(punti);
            var gruppo = new GameObject("Torri di osservazione").transform;
            gruppo.SetParent(radice, false);
            var daScoprire = MaterialiPalestra.TintaUnita("Osservazione_DaScoprire", config.DrappoDaScoprire);
            var scoperta = MaterialiPalestra.TintaUnita("Osservazione_Scoperta", config.DrappoScoperto);
            foreach (var cima in cime) Marca(cima, gruppo, config, legno, daScoprire, scoperta);
            new GameObject("Mappa").AddComponent<MappaCitta>().Imposta(punti);
            osservatore.Imposta(config);
            var nascosti = punti.Where(p => !cime.Any(c => c.Vede(p.Posizione))).Select(p => p.Nome).ToList();
            var resto = nascosti.Count == 0
                ? "tutti visti da almeno una torre"
                : $"{nascosti.Count} visti da nessuna torre, si scoprono arrivando: {string.Join(", ", nascosti)}";
            return $"{cime.Count} torri di osservazione, {punti.Count} punti d'interesse ({resto})";
        }

        /// <summary>La cima di ogni torre marcata: un luogo (Asinelli, Arengo) o una torre posata in un isolato.</summary>
        static List<CimaTorre> Cime(Ingressi ingressi, ConfigOsservazione config)
        {
            var posate = ingressi.Disposta.Isolati.SelectMany(i => i.Torri).ToDictionary(t => t.Nome);
            return LettoreLuoghi.Osservatori(File.ReadAllText(FileOsservatori)).Select(o =>
            {
                var luogo = ingressi.Luoghi.FirstOrDefault(l => l.Dati.Nome == o.Nome);
                if (luogo != null) return CimaTorre.DaLuogo(o.Nome, luogo.Impronta, luogo.Dati.Altezza, config);
                return posate.TryGetValue(o.Nome, out var torre)
                    ? CimaTorre.DaTorre(torre, config)
                    : throw new InvalidOperationException($"La torre di osservazione \"{o.Nome}\" non è né un luogo né una torre posata in un isolato.");
            }).ToList();
        }

        static List<PuntoInteresse> Punti(Ingressi ingressi)
        {
            var punti = ingressi.Luoghi.Select(l => Punto(l.Dati.Nome, TipoPunto.Luogo, l.Impronta.Centro)).ToList();
            foreach (var porta in ingressi.Porte)
            {
                var tipo = porta.Tipo switch
                {
                    TipoPorta.Porta or TipoPorta.Murata => TipoPunto.Porta,
                    TipoPorta.Torresotto => TipoPunto.Torresotto,
                    _ => (TipoPunto?)null,
                };
                if (tipo is { } t) punti.Add(Punto(porta.Nome, t, porta.Centro));
            }
            foreach (var torre in ingressi.Disposta.Isolati.SelectMany(i => i.Torri))
                punti.Add(Punto(torre.Nome, ingressi.Campanili.Contains(torre.Nome) ? TipoPunto.Campanile : TipoPunto.Torre, torre.Centro));
            punti.AddRange(ingressi.Conventi.Select(c => Punto(c.Nome, TipoPunto.Convento, c.Punto)));
            return punti;
        }

        static PuntoInteresse Punto(string nome, TipoPunto tipo, Vector2 posizione) => new() { Nome = nome, Tipo = tipo, Posizione = posizione };

        /// <summary>L'oggetto della torre sulla cima, girato come lei, con il pennone sull'angolo davanti a destra.</summary>
        static void Marca(CimaTorre cima, Transform gruppo, ConfigOsservazione config, Material legno, Material daScoprire, Material scoperta)
        {
            var torre = new GameObject($"{cima.Nome} (osservazione)").transform;
            torre.SetParent(gruppo, false);
            torre.SetPositionAndRotation(new Vector3(cima.Centro.x, cima.Quota, cima.Centro.y), Quaternion.Euler(0f, cima.Imbardata, 0f));
            var angolo = new Vector3(cima.Larghezza * 0.5f - config.RientroPennone, 0f, cima.Profondita * 0.5f - config.RientroPennone);
            var pennone = Cubo("Pennone", torre, angolo + Vector3.up * (config.AltezzaPennone * 0.5f),
                new Vector3(config.LatoPennone, config.AltezzaPennone, config.LatoPennone), legno);
            var drappo = Cubo("Drappo", torre,
                angolo + new Vector3((config.LatoPennone + config.Drappo.x) * 0.5f, config.AltezzaPennone - config.Drappo.y * 0.5f, 0f),
                new Vector3(config.Drappo.x, config.Drappo.y, SpessoreDrappo), daScoprire);
            pennone.gameObject.isStatic = true;
            torre.gameObject.AddComponent<TorreOsservazione>().Imposta(cima, drappo.GetComponent<MeshRenderer>(), daScoprire, scoperta);
        }

        /// <summary>Cubo da vedere senza collider: il pennone non deve fermare Lucio né la telecamera.</summary>
        static Transform Cubo(string nome, Transform genitore, Vector3 centro, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localPosition = centro;
            go.transform.localScale = dimensioni;
            return go.transform;
        }
    }
}
