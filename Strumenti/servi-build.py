#!/usr/bin/env python3
"""Serve la build Web su localhost con la banda limitata, come una connessione lenta.

Uso: python3 -I Strumenti/servi-build.py [--cartella Build/Web] [--porta 8765] [--mbit 20]

Non manda Content-Encoding (come itch.io): la build decomprime da sola con il Decompression Fallback.
La banda è condivisa fra tutte le connessioni (un solo secchiello di gettoni), così il totale non
supera --mbit anche quando il browser apre più richieste insieme. --mbit 0 toglie il limite.
Ogni richiesta finita scrive su stderr byte e secondi, per misurare il tempo di scaricamento.
"""
import argparse
import functools
import http.server
import sys
import threading
import time

BLOCCO = 16 * 1024
BIT_PER_BYTE = 8
BYTE_PER_MEGABIT = 1_000_000 / BIT_PER_BYTE


class Secchiello:
    """Gettoni in byte che si riempiono a velocità costante (scorta massima un blocco, niente raffiche); chi scrive aspetta quelli che mancano."""

    def __init__(self, byte_al_secondo):
        self.velocita = byte_al_secondo
        self.gettoni = 0.0
        self.ultimo = time.monotonic()
        self.chiave = threading.Lock()

    def prendi(self, quanti):
        if self.velocita <= 0:
            return
        with self.chiave:
            adesso = time.monotonic()
            self.gettoni = min(BLOCCO, self.gettoni + (adesso - self.ultimo) * self.velocita)
            self.ultimo = adesso
            self.gettoni -= quanti
            attesa = -self.gettoni / self.velocita if self.gettoni < 0 else 0.0
        if attesa > 0:
            time.sleep(attesa)


class Gestore(http.server.SimpleHTTPRequestHandler):
    secchiello = None

    def copyfile(self, sorgente, destinazione):
        inizio = time.monotonic()
        totale = 0
        while True:
            pezzo = sorgente.read(BLOCCO)
            if not pezzo:
                break
            self.secchiello.prendi(len(pezzo))
            destinazione.write(pezzo)
            totale += len(pezzo)
        secondi = time.monotonic() - inizio
        print(f"[servi] {self.path} {totale} byte in {secondi:.1f} s", file=sys.stderr, flush=True)

    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def log_message(self, formato, *argomenti):
        pass


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--cartella", default="Build/Web")
    parser.add_argument("--porta", type=int, default=8765)
    parser.add_argument("--mbit", type=float, default=20.0)
    argomenti = parser.parse_args()
    Gestore.secchiello = Secchiello(argomenti.mbit * BYTE_PER_MEGABIT)
    gestore = functools.partial(Gestore, directory=argomenti.cartella)
    server = http.server.ThreadingHTTPServer(("127.0.0.1", argomenti.porta), gestore)
    limite = f"{argomenti.mbit:g} Mbit/s" if argomenti.mbit > 0 else "senza limite"
    print(f"[servi] {argomenti.cartella} su http://127.0.0.1:{argomenti.porta}/ ({limite})", file=sys.stderr, flush=True)
    server.serve_forever()


if __name__ == "__main__":
    main()
