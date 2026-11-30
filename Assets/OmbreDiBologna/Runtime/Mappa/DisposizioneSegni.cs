using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un nome da mettere sulla mappa: il testo, la sua posizione in uv sulla tela e la priorità (0 vince).</summary>
    public readonly struct SegnoMappa
    {
        public SegnoMappa(string nome, Vector2 uv, int priorita)
        {
            Nome = nome;
            Uv = uv;
            Priorita = priorita;
        }

        public string Nome { get; }
        public Vector2 Uv { get; }
        public int Priorita { get; }
    }

    /// <summary>Un nome accettato: dove sta e su quale fila è stato messo.</summary>
    public readonly struct SegnoPosato
    {
        public SegnoPosato(string nome, Vector2 uv, int riga)
        {
            Nome = nome;
            Uv = uv;
            Riga = riga;
        }

        public string Nome { get; }
        public Vector2 Uv { get; }
        public int Riga { get; }
    }

    /// <summary>
    /// Dove vanno i nomi dei punti scoperti sulla mappa: prima i più importanti (torri e campanili, poi i luoghi, poi le
    /// porte). Ogni nome occupa lo spazio del suo testo (tante lettere, tanto largo), quindi chi non entra sulla prima fila
    /// scende sulla seconda e chi non entra da nessuna parte si salta. Così una città tutta scoperta non diventa un mucchio di
    /// nomi sovrapposti; l'ordine in cui arrivano i segni non cambia il risultato.
    /// </summary>
    public sealed class DisposizioneSegni
    {
        readonly ConfigMappa config;

        public DisposizioneSegni(ConfigMappa config)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
        }

        public List<SegnoPosato> Disponi(IEnumerable<SegnoMappa> segni)
        {
            var posati = new List<SegnoPosato>();
            if (segni == null) return posati;
            var righe = Mathf.Max(1, config.RigheSegni);
            var ordinati = segni
                .Where(segno => !string.IsNullOrEmpty(segno.Nome))
                .OrderBy(segno => segno.Priorita)
                .ThenBy(segno => segno.Uv.x)
                .ThenBy(segno => segno.Uv.y);
            foreach (var segno in ordinati)
            {
                for (var riga = 0; riga < righe; riga++)
                {
                    if (posati.Any(posato => SiAccavallano(posato, segno, riga))) continue;
                    posati.Add(new SegnoPosato(segno.Nome, segno.Uv, riga));
                    break;
                }
            }
            return posati;
        }

        /// <summary>Quanto è largo un nome sulla tela, in frazione: un carattere dopo l'altro, mai più della tela.</summary>
        public float LarghezzaStimata(string nome)
        {
            var lettere = string.IsNullOrEmpty(nome) ? 0 : nome.Length;
            return Mathf.Min(config.LarghezzaCarattereSegni * lettere, LarghezzaMassimaNome);
        }

        /// <summary>Dove mettere il centro di un nome perché non esca dalla tela.</summary>
        public float CentroInTela(string nome, float x)
        {
            var meta = LarghezzaStimata(nome) * 0.5f;
            return Mathf.Clamp(x, meta, 1f - meta);
        }

        const float LarghezzaMassimaNome = 0.8f;

        /// <summary>Due nomi si coprono se le loro caselle si toccano: larghe quanto il testo, alte una riga.</summary>
        bool SiAccavallano(SegnoPosato posato, SegnoMappa segno, int riga)
        {
            var orizzontale = (LarghezzaStimata(posato.Nome) + LarghezzaStimata(segno.Nome)) * 0.5f;
            if (Mathf.Abs(posato.Uv.x - segno.Uv.x) >= orizzontale) return false;
            var verticale = posato.Uv.y - config.SfalsamentoSegni * posato.Riga;
            var verticaleNuovo = segno.Uv.y - config.SfalsamentoSegni * riga;
            return Mathf.Abs(verticale - verticaleNuovo) < config.AltezzaSegni;
        }
    }
}
