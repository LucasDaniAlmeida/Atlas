using Atlas.Core.Authorization;
using Atlas.Testes.Fakes;

namespace Atlas.Testes;

[TestClass]
public class CommandRiskClassifierTests
{
    private static CommandRiskClassifier CreateClassifier() =>
        new(new AuthorizationOptions
        {
            ScreenBoundsProvider = () => new ScreenBounds(0, 0, 1920, 1080)
        });

    private static CommandRiskAssessment Assess(string command, params (string Key, object Value)[] parameters) =>
        CreateClassifier().Assess(TestRequests.Create(command, parameters));

    // ---------- wait ----------

    [TestMethod]
    public void Wait_valido_tem_risco_baixo()
    {
        var result = Assess("wait", ("milliseconds", 500));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, result.Risk);
    }

    [TestMethod]
    public void Wait_aceita_numero_em_texto()
    {
        var result = Assess("wait", ("milliseconds", "500"));

        Assert.IsFalse(result.IsDenied);
    }

    [TestMethod]
    public void Wait_sem_parametro_ou_invalido_e_recusado()
    {
        Assert.IsTrue(Assess("wait").IsDenied);
        Assert.IsTrue(Assess("wait", ("milliseconds", "abc")).IsDenied);
    }

    // ---------- mouse ----------

    [TestMethod]
    public void MoveMouse_dentro_da_tela_tem_risco_baixo()
    {
        var result = Assess("move_mouse", ("x", 100), ("y", 200));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, result.Risk);
    }

    [TestMethod]
    public void Click_dentro_da_tela_tem_risco_medio()
    {
        var result = Assess("click", ("x", 100), ("y", 200));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Medium, result.Risk);
    }

    [TestMethod]
    [DataRow(-1, 0)]
    [DataRow(0, -1)]
    [DataRow(1920, 0)]
    [DataRow(0, 1080)]
    [DataRow(99999, 99999)]
    public void Mouse_fora_da_tela_e_recusado(int x, int y)
    {
        Assert.IsTrue(Assess("move_mouse", ("x", x), ("y", y)).IsDenied);
        Assert.IsTrue(Assess("click", ("x", x), ("y", y)).IsDenied);
    }

    [TestMethod]
    public void Mouse_no_ultimo_pixel_valido_e_aceito()
    {
        Assert.IsFalse(Assess("click", ("x", 1919), ("y", 1079)).IsDenied);
    }

    [TestMethod]
    public void Mouse_com_parametros_ausentes_ou_invalidos_e_recusado()
    {
        Assert.IsTrue(Assess("click", ("x", 10)).IsDenied);
        Assert.IsTrue(Assess("click", ("y", 10)).IsDenied);
        Assert.IsTrue(Assess("click", ("x", "abc"), ("y", 10)).IsDenied);
        Assert.IsTrue(Assess("move_mouse").IsDenied);
    }

    [TestMethod]
    public void Mouse_sem_provedor_de_tela_nao_limita_coordenadas()
    {
        var classifier = new CommandRiskClassifier(new AuthorizationOptions());

        var result = classifier.Assess(
            TestRequests.Create("click", ("x", 99999), ("y", 99999)));

        Assert.IsFalse(result.IsDenied);
    }

    // ---------- open_application ----------

    [TestMethod]
    [DataRow("notepad.exe")]
    [DataRow("NOTEPAD.EXE")]
    [DataRow("calc")]
    public void OpenApplication_confiavel_tem_risco_baixo(string application)
    {
        var result = Assess("open_application", ("application", application));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, result.Risk);
    }

    [TestMethod]
    [DataRow("cmd.exe")]
    [DataRow("powershell")]
    [DataRow(@"C:\Windows\System32\notepad.exe")]
    [DataRow("..\\notepad.exe")]
    [DataRow("https://exemplo.com")]
    [DataRow("notepad.exe arquivo.txt")]
    [DataRow(" notepad.exe")]
    public void OpenApplication_nao_confiavel_tem_risco_alto(string application)
    {
        var result = Assess("open_application", ("application", application));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.High, result.Risk);
    }

    [TestMethod]
    public void OpenApplication_respeita_lista_personalizada()
    {
        var options = new AuthorizationOptions();
        options.TrustedApplications.Add("code.exe");

        var result = new CommandRiskClassifier(options).Assess(
            TestRequests.Create("open_application", ("application", "code.exe")));

        Assert.AreEqual(CommandRiskLevel.Low, result.Risk);
    }

    [TestMethod]
    public void OpenApplication_sem_parametro_e_recusado()
    {
        Assert.IsTrue(Assess("open_application").IsDenied);
        Assert.IsTrue(Assess("open_application", ("application", "  ")).IsDenied);
    }

    // ---------- write_text ----------

    [TestMethod]
    public void WriteText_tem_risco_medio()
    {
        var result = Assess("write_text", ("text", "Olá, Atlas"));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Medium, result.Risk);
    }

    [TestMethod]
    public void WriteText_sem_texto_e_recusado()
    {
        Assert.IsTrue(Assess("write_text").IsDenied);
        Assert.IsTrue(Assess("write_text", ("text", "")).IsDenied);
    }

    [TestMethod]
    public void WriteText_descricao_nao_contem_caracteres_de_controle()
    {
        // Quebra de linha e ESC poderiam forjar o prompt de confirmação.
        var result = Assess("write_text", ("text", "linha1\nlinha2\r\u001b[31mvermelho\u202Ereverso"));

        Assert.IsFalse(result.Description.Any(char.IsControl));
        Assert.IsFalse(result.Description.Contains('\u202E'));
        Assert.IsTrue(result.Description.Contains("\\n"));
    }

    [TestMethod]
    public void WriteText_descricao_longa_e_truncada()
    {
        var result = Assess("write_text", ("text", new string('a', 500)));

        Assert.IsTrue(result.Description.Length < 200);
        Assert.IsTrue(result.Description.Contains("(+420 caracteres)"));
    }

    // ---------- press_key ----------

    [TestMethod]
    [DataRow("UP")]
    [DataRow("pagedown")]
    [DataRow("Home")]
    public void PressKey_de_navegacao_tem_risco_baixo(string key)
    {
        var result = Assess("press_key", ("key", key));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, result.Risk);
    }

    [TestMethod]
    [DataRow("ENTER")]
    [DataRow("esc")]
    [DataRow("escape")]
    [DataRow("del")]
    [DataRow("BACKSPACE")]
    [DataRow("a")]
    [DataRow("5")]
    [DataRow("F5")]
    [DataRow("f12")]
    public void PressKey_conhecida_tem_risco_medio(string key)
    {
        var result = Assess("press_key", ("key", key));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Medium, result.Risk);
    }

    [TestMethod]
    [DataRow("%{F4}")]
    [DataRow("{ENTER}")]
    [DataRow("~")]
    [DataRow("^")]
    [DataRow("ENTER{ENTER}")]
    [DataRow("F25")]
    [DataRow("F0")]
    [DataRow("abc")]
    [DataRow("  ")]
    public void PressKey_desconhecida_ou_crua_e_recusada(string key)
    {
        Assert.IsTrue(Assess("press_key", ("key", key)).IsDenied);
    }

    [TestMethod]
    public void PressKey_sem_parametro_e_recusada()
    {
        Assert.IsTrue(Assess("press_key").IsDenied);
    }

    // ---------- hotkey ----------

    [TestMethod]
    [DataRow("CTRL+C", CommandRiskLevel.Low)]
    [DataRow("ctrl+a", CommandRiskLevel.Low)]
    [DataRow("CTRL+SHIFT+S", CommandRiskLevel.Medium)]
    [DataRow("CTRL+V", CommandRiskLevel.Medium)]
    [DataRow("ALT+TAB", CommandRiskLevel.Medium)]
    [DataRow("ENTER", CommandRiskLevel.Medium)]
    [DataRow("ALT+F4", CommandRiskLevel.High)]
    [DataRow("F4+alt", CommandRiskLevel.High)]
    [DataRow("alt + f4", CommandRiskLevel.High)]
    [DataRow("CONTROL+W", CommandRiskLevel.High)]
    [DataRow("CTRL+SHIFT+DEL", CommandRiskLevel.High)]
    [DataRow("SHIFT+DELETE", CommandRiskLevel.High)]
    public void Hotkey_e_classificada_independente_de_ordem_e_caixa(string keys, CommandRiskLevel expected)
    {
        var result = Assess("hotkey", ("keys", keys));

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(expected, result.Risk);
    }

    [TestMethod]
    [DataRow("%{F4}")]
    [DataRow("^{ESC}")]
    [DataRow("CTRL+")]
    [DataRow("CTRL")]
    [DataRow("CTRL+A+B")]
    [DataRow("WIN+R")]
    [DataRow("CTRL+{ENTER}")]
    [DataRow("")]
    public void Hotkey_invalida_ou_crua_e_recusada(string keys)
    {
        Assert.IsTrue(Assess("hotkey", ("keys", keys)).IsDenied);
    }

    [TestMethod]
    public void Hotkey_sem_parametro_e_recusada()
    {
        Assert.IsTrue(Assess("hotkey").IsDenied);
    }

    // ---------- comandos desconhecidos e nomes ----------

    [TestMethod]
    public void Comando_sem_politica_tem_risco_alto_sem_ser_recusado()
    {
        var result = Assess("format_disk");

        Assert.IsFalse(result.IsDenied);
        Assert.AreEqual(CommandRiskLevel.High, result.Risk);
    }

    [TestMethod]
    public void Nome_do_comando_ignora_maiusculas_como_o_registro()
    {
        var open = Assess("OPEN_APPLICATION", ("application", "cmd.exe"));
        var click = Assess("Click", ("x", 1), ("y", 1));

        Assert.AreEqual(CommandRiskLevel.High, open.Risk);
        Assert.AreEqual(CommandRiskLevel.Medium, click.Risk);
    }

    [TestMethod]
    public void Nome_vazio_e_recusado()
    {
        Assert.IsTrue(Assess("").IsDenied);
        Assert.IsTrue(Assess("   ").IsDenied);
    }

    [TestMethod]
    public void Assess_com_pedido_nulo_lanca_excecao()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => CreateClassifier().Assess(null!));
    }

    // ---------- file management ----------

    [TestMethod]
    public void ListFiles_e_SearchFiles_tem_risco_baixo()
    {
        var list = Assess("list_files", ("directory", @"C:\\Temp"));
        var search = Assess("search_files",
            ("directory", @"C:\\Temp"),
            ("search_term", "relatorio"),
            ("recursive", true));

        Assert.IsFalse(list.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, list.Risk);
        Assert.IsFalse(search.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, search.Risk);
    }

    [TestMethod]
    public void FileCommands_validam_parametros_obrigatorios()
    {
        Assert.IsTrue(Assess("list_files").IsDenied);
        Assert.IsTrue(Assess("search_files", ("directory", @"C:\\Temp")).IsDenied);
        Assert.IsTrue(Assess("open_file").IsDenied);
        Assert.IsTrue(Assess("create_folder", ("path", " ")).IsDenied);
    }

    [TestMethod]
    public void SearchFiles_recursivo_invalido_e_recusado()
    {
        var result = Assess("search_files",
            ("directory", @"C:\\Temp"),
            ("search_term", "relatorio"),
            ("recursive", "talvez"));

        Assert.IsTrue(result.IsDenied);
    }

    [TestMethod]
    public void OpenFile_tem_risco_baixo_e_CreateFolder_risco_medio()
    {
        var open = Assess("open_file", ("path", @"C:\\Temp\\relatorio.pdf"));
        var create = Assess("create_folder", ("path", @"C:\\Temp\\Relatorios"));

        Assert.IsFalse(open.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Low, open.Risk);
        Assert.IsFalse(create.IsDenied);
        Assert.AreEqual(CommandRiskLevel.Medium, create.Risk);
    }


    // ---------- run_script ----------

    [TestMethod]
    public void RunScript_em_diretorio_autorizado_tem_risco_medio()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AtlasScriptTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var script = Path.Combine(directory, "rotina.py");
        File.WriteAllText(script, "print('ok')");

        try
        {
            var options = new AuthorizationOptions { AllowedScriptDirectories = [directory] };
            var result = new CommandRiskClassifier(options).Assess(
                TestRequests.Create("run_script", ("path", script)));

            Assert.IsFalse(result.IsDenied);
            Assert.AreEqual(CommandRiskLevel.Medium, result.Risk);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RunScript_fora_do_diretorio_autorizado_e_recusado()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AtlasScriptTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var script = Path.Combine(directory, "rotina.py");
        File.WriteAllText(script, "print('ok')");

        try
        {
            var allowed = Path.Combine(directory, "permitidos");
            Directory.CreateDirectory(allowed);
            var options = new AuthorizationOptions { AllowedScriptDirectories = [allowed] };
            var result = new CommandRiskClassifier(options).Assess(
                TestRequests.Create("run_script", ("path", script)));

            Assert.IsTrue(result.IsDenied);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RunScript_recusa_extensao_argumentos_e_timeout_invalidos()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AtlasScriptTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var script = Path.Combine(directory, "rotina.py");
        var wrongExtension = Path.Combine(directory, "rotina.exe");
        File.WriteAllText(script, "print('ok')");
        File.WriteAllText(wrongExtension, "not an executable");

        try
        {
            var options = new AuthorizationOptions { AllowedScriptDirectories = [directory] };
            var classifier = new CommandRiskClassifier(options);

            Assert.IsTrue(classifier.Assess(TestRequests.Create(
                "run_script", ("path", wrongExtension))).IsDenied);
            Assert.IsTrue(classifier.Assess(TestRequests.Create(
                "run_script", ("path", script), ("arguments", "[1,2]"))).IsDenied);
            Assert.IsTrue(classifier.Assess(TestRequests.Create(
                "run_script", ("path", script), ("timeout_seconds", 999))).IsDenied);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

}
