# TiMini Print UI

Interface gráfica desktop (WPF / Windows) para imprimir documentos em impressoras térmicas de 58mm, usando o [TiMini-Print](https://github.com/Dejniel/TiMini-Print) como backend de impressão.

## O que faz

- Editor de texto rico com suporte a **negrito**, *itálico*, sublinhado, tamanho de fonte, cor e alinhamento
- Área de edição com guia visual representando a largura real de 58mm (~48mm imprimíveis)
- Zoom visual da área de edição (50% a 300%) sem afetar a saída impressa
- Geração de PDF com as dimensões exatas do papel térmico via **PdfSharp 6.2.0**
- Envio do PDF ao script Python do TiMini-Print via `Process.Start`
- Log completo da saída do script (stdout + stderr + exit code) acessível pelo menu ou botão
- Configurações persistidas em `appsettings.json` (caminho do Python, script e nome Bluetooth)

## Requisitos

- Windows 10/11
- .NET 8 Runtime
- Python 3
- **TiMini-Print** instalado (veja abaixo)

## Instalando o TiMini-Print

Este aplicativo depende do [TiMini-Print](https://github.com/Dejniel/TiMini-Print) para comunicar com a impressora térmica via Bluetooth. Siga as instruções do repositório original para instalar:

1. Acesse [https://github.com/Dejniel/TiMini-Print](https://github.com/Dejniel/TiMini-Print)
2. Siga as instruções de instalação da página (clone ou baixe o repositório e instale as dependências Python indicadas no `README` do projeto)
3. Anote o caminho completo onde o arquivo `timiniprint.py` foi salvo — você vai precisar dele na configuração abaixo

## Configuração

Abra o menu **Configurações** e preencha:

| Campo | Exemplo | Observação |
|---|---|---|
| `python.exe` | `python3` ou `C:\Python312\python.exe` | Caminho do interpretador Python 3 |
| `timiniprint.py` | `C:\apps\TiMini-Print\timiniprint.py` | **Caminho completo** até o arquivo `timiniprint.py` |
| `Bluetooth (nome)` | `MX06` | Nome do dispositivo; deixe em branco para detecção automática |

> **Importante:** o campo `timiniprint.py` deve conter o caminho completo incluindo o nome do arquivo ao final, por exemplo `C:\apps\TiMini-Print\timiniprint.py`. O aplicativo não encontrará o script se o caminho terminar apenas na pasta.

## Uso

1. Digite e formate o texto na área de edição
2. Clique em **Imprimir 🖨️** — o app gera `ultimo_envio.pdf` e chama o script Python
3. Verifique o resultado no **📋 Log** (menu ou botão na barra inferior)

O arquivo `ultimo_envio.pdf` fica na pasta do executável e é sobrescrito a cada impressão — útil para inspecionar o que foi enviado.

## Créditos

Baseado no **TiMini-Print** de [Dejniel](https://github.com/Dejniel/TiMini-Print) — o script Python responsável pela comunicação com a impressora térmica.
