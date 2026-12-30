using System;
using System.Collections.Generic;
using System.Text;


namespace Atlas.IA.Capabilities;

public static class AtlasCapabilities
{
    public const string Text = """
    Comandos disponíveis no Atlas:

    1. open_application
       Descrição:
       Abre uma aplicação no computador.

       Parâmetros:
       - application: string, obrigatório.
         Nome do executável ou caminho da aplicação.
    Text
    2. wait
       Descrição:
       Aguarda um período antes de continuar.

       Parâmetros:
       - milliseconds: int, obrigatório.
         Tempo de espera em milissegundos.

    3. write_text
       Descrição:
       Escreve texto na janela atualmente ativa.

       Parâmetros:
       - text: string, obrigatório.
         Texto que deve ser escrito.
    4  - click
    Descrição: realiza um clique esquerdo do mouse em uma coordenada da tela.
    Parâmetros:
      - x: int, obrigatório
      - y: int, obrigatório
    5 - move_mouse
    Descrição: move o cursor do mouse para uma coordenada absoluta da tela sem clicar.
    Parâmetros:
      - x: int, obrigatório
      - y: int, obrigatório
    6 - press_key
    Descrição: pressiona uma única tecla do teclado.
    Parâmetros:
      - key: string, obrigatório

        Teclas suportadas incluem:
          ENTER
          TAB
          ESC
          BACKSPACE
          DELETE
          HOME
          END
          PAGEUP
          PAGEDOWN
          UP
          DOWN
          LEFT
          RIGHT
          SPACE

    7 - hotkey
    Descrição: executa uma combinação de teclas.
    Parâmetros:
      - keys: string, obrigatório

    Formato:
      As teclas devem ser separadas por +.

    Exemplos:
      CTRL+C
      CTRL+V
      CTRL+A
      CTRL+S
      CTRL+SHIFT+S
      ALT+TAB
      ALT+F4

    8. list_files
       Descrição:
       Lista arquivos e pastas de um diretório (máximo de 100 itens).

       Parâmetros:
       - directory: string, obrigatório. Caminho da pasta.

    9. search_files
       Descrição:
       Pesquisa arquivos pelo nome dentro de uma pasta. A pesquisa em subpastas
       é opcional e tem profundidade máxima de 10 níveis.

       Parâmetros:
       - directory: string, obrigatório. Pasta onde a pesquisa começa.
       - search_term: string, obrigatório. Trecho do nome do arquivo.
       - recursive: boolean, opcional. Padrão false.

    10. open_file
        Descrição:
        Abre um arquivo existente no aplicativo padrão do Windows.
        Este comando exige confirmação do usuário.

        Parâmetros:
        - path: string, obrigatório. Caminho completo do arquivo.

    11. create_folder
        Descrição:
        Cria uma pasta, incluindo diretórios intermediários que ainda não existam.

        Parâmetros:
        - path: string, obrigatório. Caminho completo da nova pasta.
    """;
}