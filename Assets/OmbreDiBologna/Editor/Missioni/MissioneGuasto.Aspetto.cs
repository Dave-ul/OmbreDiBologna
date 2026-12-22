using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La parte visibile del Guasto: la folla fitta in Strada San Donato, l'altare col reliquiario dorato, i fuochi e le
    /// colonne di fumo. Sta a parte per tenere corto <see cref="MissioneGuasto"/>.
    /// </summary>
    public static partial class MissioneGuasto
    {
        const int ColonneFolla = 32;
        const int FileDiFolla = 7;
        const float ScostamentoFileFolla = 1.15f;
        const float PassoColonneFolla = 1.05f;
        const float DistanzaPrimaFila = 1.2f;
        /// <summary>Nessuno della folla sta sopra il rialzo di Marescotti.</summary>
        const float RaggioLiberoMarescotti = 2.2f;

        /// <summary>La folla davanti al palazzo: figure ferme in una mesh sola, ma sempre <see cref="Popolano"/>.</summary>
        static void CreaFolla(Transform genitore, PostiMissioneGuasto posti, ConfigFolla config, int livello, Vector3 destra, Vector3 avanti)
        {
            var folla = Gruppo("Folla di Strada San Donato", genitore);
            var fermi = new FollaFerma(Gruppo("Folla ferma", folla), config, livello);
            var caso = new System.Random(SemeFolla);
            var centro = (ColonneFolla - 1) * 0.5f;
            for (var fila = 0; fila < FileDiFolla; fila++)
                for (var colonna = 0; colonna < ColonneFolla; colonna++)
                {
                    var scostamento = (colonna - centro) * PassoColonneFolla +
                                      (float)(caso.NextDouble() - 0.5) * 0.4f;
                    // Un corridoio al centro lascia vedere il portico e il rialzo di Marescotti dalla strada.
                    if (Mathf.Abs(scostamento) < 2.2f && fila < 4) continue;
                    var piedi = posti.Folla + avanti * (DistanzaPrimaFila + fila * ScostamentoFileFolla +
                                                       (float)(caso.NextDouble() - 0.5) * 0.35f) +
                                destra * scostamento;
                    var scarto = piedi - posti.Marescotti;
                    scarto.y = 0f;
                    if (scarto.magnitude < RaggioLiberoMarescotti) continue;
                    var imbardata = Imbardata(piedi, posti.Marescotti) + (float)(caso.NextDouble() - 0.5) * 30f;
                    fermi.Aggiungi(piedi, imbardata, Aspetto(caso));
                }
            fermi.Unisci("Missione5Folla");
        }

        /// <summary>La tovaglia chiara dell'altare, perché il legno scuro non si mangi la cappella.</summary>
        static void CreaTovaglia(Transform cappella, PostiMissioneGuasto posti, MaterialiCitta materiali, Vector3 destra,
            Vector3 avanti)
        {
            var tovaglia = MaterialiPalestra.TintaUnita("Missione_Tovaglia", new Color(0.93f, 0.91f, 0.85f));
            var c = posti.Cappella;
            Scatola(cappella, "Tovaglia dell'altare", c + Vector3.up * (AltezzaAltare + 0.03f),
                new Vector3(2.4f, 0.06f, 0.95f), tovaglia, destra, avanti);
            Scatola(cappella, "Tovaglia davanti", c + avanti * 0.44f + Vector3.up * (AltezzaAltare * 0.5f),
                new Vector3(2.4f, AltezzaAltare * 0.9f, 0.04f), tovaglia, destra, avanti);
        }

        /// <summary>Il reliquiario dorato: cassetta con coperchio e croce, riconoscibile da lontano.</summary>
        static void CreaReliquiario(Transform cappella, PostiMissioneGuasto posti, GestoreMissione gestore, Missione missione,
            MaterialiCitta materiali)
        {
            var facoltativo = Facoltativo(missione, "cappella");
            if (facoltativo == null) return;
            var oro = MaterialiPalestra.Emissivo("Missione_Oro", new Color(0.98f, 0.78f, 0.3f), 1.4f);
            var base_ = posti.Cappella + Vector3.up * (AltezzaAltare + 0.06f + AltezzaReliquiario * 0.5f);
            var reliquiario = Scatola(cappella, "Reliquiario", base_, new Vector3(0.72f, AltezzaReliquiario, 0.5f), oro);
            Scatola(cappella, "Coperchio del reliquiario",
                base_ + Vector3.up * (AltezzaReliquiario * 0.5f + 0.05f), new Vector3(0.8f, 0.1f, 0.58f), oro);
            Scatola(cappella, "Croce del reliquiario",
                base_ + Vector3.up * (AltezzaReliquiario * 0.5f + 0.26f), new Vector3(0.09f, 0.36f, 0.09f), oro);
            Scatola(cappella, "Braccio della croce",
                base_ + Vector3.up * (AltezzaReliquiario * 0.5f + 0.3f), new Vector3(0.28f, 0.08f, 0.08f), oro);
            var interazione = reliquiario.gameObject.AddComponent<InterazioneFacoltativo>();
            interazione.Imposta(facoltativo, gestore, reliquiario.gameObject);
        }

        /// <summary>Fuochi nel cortile e davanti alla facciata, lanterne, e tre colonne di fumo sul tetto del palazzo.</summary>
        static void CreaFuocoELanterne(Transform genitore, PostiMissioneGuasto posti, ImprontaLuogo palazzo,
            float altezzaPalazzo, ConfigAtmosfera atmosfera, MaterialiCitta materiali, Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Fuoco e lanterne", genitore);
            var effetti = CostruttoreEffetti.Prepara();
            var fiamma = effetti.Fiamma;
            var fiammaLanterna = MaterialiPalestra.Emissivo("Atmosfera_Fiamma", atmosfera.ColoreFiamma,
                atmosfera.EmissioneFiamma);
            var guasto = AssetGenerati.Configurazione<ConfigGuasto>("ConfigGuasto");
            for (var i = 0; i < 3; i++)
            {
                var lato = i % 2 == 0 ? -1f : 1f;
                var punto = posti.Cortile + destra * (lato * 7f) + avanti * ((i - 1) * 5f);
                Braciere(gruppo, $"Braciere {i}", punto, i % 2 == 0 ? fiamma : effetti.FiammaDue, atmosfera, materiali,
                    guasto, destra, avanti);
            }
            // Due focolai sulla strada, ai lati della folla: si vedono dalla facciata e dalle finestre.
            for (var i = 0; i < 2; i++)
            {
                var punto = posti.Folla + destra * ((i - 0.5f) * 12f) + avanti * 1.5f;
                Braciere(gruppo, $"Focolaio di strada {i}", punto, i % 2 == 0 ? fiamma : effetti.FiammaDue, atmosfera,
                    materiali, guasto, destra, avanti);
            }
            var legno = materiali.Legno;
            CostruttoreAtmosfera.Lanterna("Lanterna del cortile", gruppo, posti.Cortile + destra * 9f + Vector3.up * 2.6f,
                atmosfera, legno, fiammaLanterna);
            // Dentro la cappella una luce calda senza lanterna: fuori non fa strisce sui lati della porta e non abbaglia l'obiettivo.
            var luceCappella = new GameObject("Luce della cappella").AddComponent<Light>();
            luceCappella.transform.SetParent(gruppo, false);
            luceCappella.transform.position = posti.Cappella + destra * 1.4f + Vector3.up * 3.2f;
            luceCappella.type = LightType.Point;
            luceCappella.range = 7f;
            luceCappella.color = atmosfera.ColoreFiamma;
            luceCappella.intensity = 1.6f;
            luceCappella.shadows = LightShadows.None;
            luceCappella.gameObject.AddComponent<LuceNotturna>().Imposta(luceCappella, null, 1.6f, 0.2f);
            CreaColonneDiFumo(gruppo, posti, palazzo, altezzaPalazzo, guasto, avanti);
        }

        static void Braciere(Transform genitore, string nome, Vector3 punto, Material fiamma, ConfigAtmosfera atmosfera,
            MaterialiCitta materiali, ConfigGuasto guasto, Vector3 destra, Vector3 avanti)
        {
            Scatola(genitore, nome, punto + Vector3.up * (AltezzaVascaFuoco * 0.5f),
                new Vector3(1f, AltezzaVascaFuoco, 1f), materiali.Legno, destra, avanti);
            var fuoco = Particelle(genitore, $"Fuoco di {nome}", punto + Vector3.up * (AltezzaVascaFuoco + 0.35f), 0.35f,
                fiamma, guasto.ParticelleFiamma, 0.8f, true, 0.5f, 0.9f, -0.05f);
            fuoco.Play();
            var luce = new GameObject($"Luce di {nome}").AddComponent<Light>();
            luce.transform.SetParent(fuoco.transform, false);
            luce.type = LightType.Point;
            luce.range = guasto.RaggioFuoco;
            luce.color = atmosfera.ColoreFiamma;
            luce.intensity = guasto.IntensitaFuoco;
            luce.shadows = LightShadows.None;
            luce.gameObject.AddComponent<LuceNotturna>().Imposta(luce, null, guasto.IntensitaFuoco, 0.2f);
        }

        /// <summary>Tre colonne di fumo sul palazzo, dalla facciata al fondo: si vedono dalla strada e dai tetti.</summary>
        static void CreaColonneDiFumo(Transform genitore, PostiMissioneGuasto posti, ImprontaLuogo palazzo,
            float altezzaPalazzo, ConfigGuasto guasto, Vector3 avanti)
        {
            var effetti = CostruttoreEffetti.Prepara();
            var facciata = posti.Folla - avanti * PianoMissioneGuasto.DistanzaFollaDallaFacciata;
            var centro = palazzo.Centro;
            var quota = altezzaPalazzo + 1f;
            var punti = new[]
            {
                new Vector3(facciata.x, quota, facciata.z),
                new Vector3(centro.x, quota, centro.y),
                new Vector3(centro.x, quota, centro.y) - avanti * 30f,
            };
            for (var i = 0; i < punti.Length; i++)
                Fumo(genitore, $"Colonna di fumo {i}", punti[i], i == 0 ? effetti.FumoNero : effetti.FumoGrigio, guasto);
        }

        static ParticleSystem Fumo(Transform genitore, string nome, Vector3 posizione, Material materiale, ConfigGuasto guasto)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.position = posizione;
            var sistema = go.AddComponent<ParticleSystem>();
            var main = sistema.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = guasto.DurataFumo;
            main.startSpeed = guasto.VelocitaFumo;
            main.startSize = guasto.DimensioneFumo;
            main.startColor = Color.white;
            main.maxParticles = guasto.ParticelleFumo;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.01f;
            var emission = sistema.emission;
            emission.enabled = true;
            emission.rateOverTime = guasto.ParticelleFumo / guasto.DurataFumo;
            var shape = sistema.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = guasto.RaggioFumo;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colore.color = gradiente;
            var dimensione = sistema.sizeOverLifetime;
            dimensione.enabled = true;
            dimensione.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.5f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materiale;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return sistema;
        }

        static ParticleSystem Polvere(Transform genitore, Vector3 centro, MaterialiCitta materiali, ConfigGuasto guasto)
        {
            var materiale = CostruttoreEffetti.Prepara().Polvere;
            return Particelle(genitore, "Polvere", centro, 2.5f, materiale, guasto.ParticellePolvere, guasto.DurataPolvere,
                false, 0.6f, 1.4f, 0.4f);
        }

        static ParticleSystem Particelle(Transform genitore, string nome, Vector3 posizione, float raggio,
            Material materiale, int massimo, float durata, bool fiamma, float velocita, float dimensione, float gravita)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.position = posizione;
            var sistema = go.AddComponent<ParticleSystem>();
            var main = sistema.main;
            main.loop = fiamma;
            // Le fiamme devono partire da sole: lo stato di Play in Edit mode non si salva nella scena.
            main.playOnAwake = fiamma;
            main.startLifetime = durata;
            main.startSpeed = velocita;
            main.startSize = dimensione;
            main.startColor = Color.white;
            main.maxParticles = massimo;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravita;
            var emission = sistema.emission;
            emission.enabled = true;
            emission.rateOverTime = fiamma ? massimo : 0f;
            var shape = sistema.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = raggio;
            // Polvere e fiamme sfumano e crescono: le particelle URP moltiplicano il colore del vertex.
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            var tintaFine = fiamma ? new Color(1f, 0.62f, 0.38f, 1f) : new Color(0.86f, 0.82f, 0.76f, 1f);
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tintaFine, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colore.color = gradiente;
            var curvaDimensione = sistema.sizeOverLifetime;
            curvaDimensione.enabled = true;
            curvaDimensione.size = new ParticleSystem.MinMaxCurve(1f,
                fiamma
                    ? new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.2f), new Keyframe(1f, 0.35f))
                    : new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.35f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materiale;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return sistema;
        }
    }
}
