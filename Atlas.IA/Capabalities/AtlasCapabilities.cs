namespace Atlas.IA.Capabilities;

public static class AtlasCapabilities
{
    public const string Text = """
    Comandos disponíveis no Atlas:

    1. open_application
       Descrição:
       Abre uma aplicação no computador.

       Parâmetros:
       - application: string, obrigatório. Nome do executável ou caminho da aplicação.

    2. wait
       Descrição:
       Aguarda um período antes de continuar.

       Parâmetros:
       - milliseconds: int, obrigatório. Tempo de espera em milissegundos.

    3. write_text
       Descrição:
       Escreve texto na janela atualmente ativa.

       Parâmetros:
       - text: string, obrigatório. Texto que deve ser escrito.

    4. click
       Descrição:
       Realiza um clique esquerdo do mouse em uma coordenada da tela.

       Parâmetros:
       - x: int, obrigatório.
       - y: int, obrigatório.

    5. move_mouse
       Descrição:
       Move o cursor do mouse para uma coordenada absoluta da tela sem clicar.

       Parâmetros:
       - x: int, obrigatório.
       - y: int, obrigatório.

    6. press_key
       Descrição:
       Pressiona uma única tecla do teclado.

       Parâmetros:
       - key: string, obrigatório. Tecla suportada, como ENTER, TAB, ESC, DELETE,
         HOME, END, PAGEUP, PAGEDOWN, UP, DOWN, LEFT, RIGHT ou SPACE.

    7. hotkey
       Descrição:
       Executa uma combinação de teclas. As teclas devem ser separadas por +.

       Parâmetros:
       - keys: string, obrigatório.

       Exemplos:
       CTRL+C, CTRL+V, CTRL+A, CTRL+S, CTRL+SHIFT+S, ALT+TAB, ALT+F4.

    8. list_files
       Descrição:
       Lista arquivos e pastas de um diretório. Retorna no máximo 100 itens.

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
        Abre documentos e arquivos comuns no aplicativo padrão do Windows sem confirmação.
        Bloqueia extensões executáveis, scripts e atalhos (.exe, .bat, .cmd, .ps1,
        .vbs, .js, .py, .ahk, .msi, .scr, .lnk, .url e outras). Para executar programas,
        use open_application, que aplica a política de risco própria.

        Parâmetros:
        - path: string, obrigatório. Caminho completo do arquivo.

    11. create_folder
        Descrição:
        Cria uma pasta, incluindo diretórios intermediários que ainda não existam.

        Parâmetros:
        - path: string, obrigatório. Caminho completo da nova pasta.
    
    12. run_script
        Descrição:
        Executa scripts Python (.py) ou AutoHotkey (.ahk) dentro dos diretórios autorizados.
        O processo é iniciado sem shell, captura saída e erros e tem limite de execução.

        Parâmetros:
        - path: string, obrigatório. Caminho completo do script.
        - arguments: array de strings, opcional. Argumentos passados ao script.
        - timeout_seconds: int, opcional. Limite de execução entre 1 e 300 segundos (padrão 30).
    """;
}
