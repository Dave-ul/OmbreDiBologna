using System;
using System.Linq;
using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;
using Random = System.Random;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La folla della piazza di prova: quattro gruppi di popolani con le loro tappe. Uno va e viene sotto il portico sud, una coppia
    /// sotto quello ovest (in due non bastano a nascondere Lucio), uno gira per il mercato e sosta davanti ai banchi, uno attraversa
    /// la piazza fino davanti alla sentinella del vicolo est. Aspetto e passo vengono da un seme fisso, così la scena è sempre uguale.
    /// </summary>
    public static class FollaPiazza
    {
        public const string GruppoDellaSentinella = "Gruppo della sentinella";
        const int Seme = 1506;
        const double QuotaDonne = 0.5;

        /// <summary>I gruppi: nome, membri e tappe (x, z, sosta, imbardata o NaN se il gruppo non si gira).</summary>
        static readonly (string Nome, int Membri, (float X, float Z, float Sosta, float Imbardata)[] Tappe)[] Gruppi =
        {
            ("Gruppo del portico sud", 4, new[] { (-24f, -26.5f, 2f, float.NaN), (22f, -26.5f, 2f, float.NaN) }),
            ("Coppia del portico ovest", 2, new[] { (-26.5f, -22f, 1.5f, float.NaN), (-26.5f, 22f, 1.5f, float.NaN) }),
            ("Gruppo del mercato", 3, new[]
            {
                (-26.5f, -8f, 1f, float.NaN), (9f, -9.5f, 5f, 180f), (15f, -9.5f, 5f, 0f), (14f, -3f, 0.5f, float.NaN), (-26.5f, -3f, 1f, float.NaN),
            }),
            (GruppoDellaSentinella, 4, new[] { (-20f, 4f, 3f, float.NaN), (16f, 4f, 6f, 90f), (16f, 18f, 1f, float.NaN), (-20f, 18f, 1f, float.NaN) }),
        };

        /// <summary>Dove parte (e attorno a cui sta in crocchio) il gruppo col nome dato.</summary>
        public static Vector3 Partenza(string nome)
        {
            var gruppo = Gruppi.FirstOrDefault(g => g.Nome == nome);
            if (gruppo.Tappe == null) throw new ArgumentException($"Nella piazza non c'è il gruppo \"{nome}\"", nameof(nome));
            return new Vector3(gruppo.Tappe[0].X, 0f, gruppo.Tappe[0].Z);
        }

        /// <summary>Crea i gruppi con i loro popolani (livello Folla); restituisce quanti popolani ci sono.</summary>
        public static int Crea(Transform genitore, ConfigFolla config, CostruttorePopolano.Materiali materiali, int livello)
        {
            var folla = Gruppo("Folla", genitore);
            var caso = new Random(Seme);
            var popolani = 0;
            foreach (var (nome, membri, dati) in Gruppi)
            {
                var tappe = Tappe(dati);
                var imbardata = Direzione(tappe[0].Posizione, tappe[1 % tappe.Length].Posizione);
                var gruppo = Gruppo(nome, folla);
                gruppo.SetPositionAndRotation(tappe[0].Posizione, Quaternion.Euler(0f, imbardata, 0f));
                var persone = new Popolano[membri];
                for (var i = 0; i < membri; i++)
                {
                    var posto = FormazioneGruppo.InMondo(tappe[0].Posizione, imbardata, FormazioneGruppo.Posto(i, membri, config));
                    persone[i] = CostruttorePopolano.Crea($"Popolano {i + 1}", gruppo, posto, imbardata, Aspetto(caso, config), config, materiali,
                        livello);
                }
                gruppo.gameObject.AddComponent<GruppoFolla>().Imposta(config, tappe, persone, Variato(caso, config.VelocitaGruppi,
                    config.VariazioneVelocita));
                popolani += membri;
            }
            return popolani;
        }

        static CostruttorePopolano.Aspetto Aspetto(Random caso, ConfigFolla config) => new(
            Variato(caso, config.AltezzaMedia, config.VariazioneAltezza),
            caso.NextDouble() < QuotaDonne,
            caso.Next(MaterialiPalestra.VestiPopolani.Length),
            caso.Next(MaterialiPalestra.BerrettePopolani.Length),
            (float)caso.NextDouble());

        /// <summary>Un valore a caso tra media meno scarto e media più scarto.</summary>
        static float Variato(Random caso, float media, float scarto) => media + scarto * (float)(caso.NextDouble() * 2.0 - 1.0);

        static float Direzione(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        static TappaRonda[] Tappe((float X, float Z, float Sosta, float Imbardata)[] dati) =>
            dati.Select(t => new TappaRonda
            {
                Posizione = new Vector3(t.X, 0f, t.Z), Sosta = t.Sosta, Orienta = !float.IsNaN(t.Imbardata),
                Imbardata = float.IsNaN(t.Imbardata) ? 0f : t.Imbardata,
            }).ToArray();
    }
}
