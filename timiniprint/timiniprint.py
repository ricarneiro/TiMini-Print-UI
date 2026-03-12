#!/usr/bin/env python3
"""
timiniprint.py — Script placeholder para impressão em impressora térmica 58mm.
Substitua este arquivo pela implementação real do TiMini-Print.

Argumentos:
  --pdf <caminho>       Caminho do arquivo PDF a imprimir (obrigatório)
  --bluetooth <nome>    Nome do dispositivo Bluetooth (opcional)
"""

import argparse
import sys
import os


def main():
    parser = argparse.ArgumentParser(
        description="TiMini Print — imprime PDF em impressora térmica 58mm"
    )
    parser.add_argument("--pdf", required=True, help="Caminho do PDF a imprimir")
    parser.add_argument("--bluetooth", default="", help="Nome do dispositivo Bluetooth")
    args = parser.parse_args()

    if not os.path.isfile(args.pdf):
        print(f"ERRO: Arquivo PDF não encontrado: {args.pdf}", file=sys.stderr)
        sys.exit(1)

    print(f"TiMini Print iniciado.")
    print(f"  PDF: {args.pdf}")
    if args.bluetooth:
        print(f"  Bluetooth: {args.bluetooth}")

    # === Implemente aqui a lógica de impressão ===
    print("AVISO: Este é o script placeholder. Implemente a lógica de impressão.")

    sys.exit(0)


if __name__ == "__main__":
    main()
