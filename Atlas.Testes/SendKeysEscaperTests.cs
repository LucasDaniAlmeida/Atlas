using Atlas.Core.Commands.Keyboard;

namespace Atlas.Testes;

[TestClass]
public class SendKeysEscaperTests
{
    [TestMethod]
    public void Escape_nao_altera_texto_comum()
    {
        Assert.AreEqual("Olá, Atlas 123", SendKeysEscaper.Escape("Olá, Atlas 123"));
    }

    [TestMethod]
    public void Escape_texto_vazio_retorna_vazio()
    {
        Assert.AreEqual(string.Empty, SendKeysEscaper.Escape(string.Empty));
    }

    [TestMethod]
    [DataRow("+", "{+}")]
    [DataRow("^", "{^}")]
    [DataRow("%", "{%}")]
    [DataRow("~", "{~}")]
    [DataRow("(", "{(}")]
    [DataRow(")", "{)}")]
    [DataRow("[", "{[}")]
    [DataRow("]", "{]}")]
    [DataRow("{", "{{}")]
    [DataRow("}", "{}}")]
    public void Escape_protege_cada_caractere_especial(string input, string expected)
    {
        Assert.AreEqual(expected, SendKeysEscaper.Escape(input));
    }

    [TestMethod]
    public void Escape_impede_que_o_texto_simule_atalho()
    {
        // "%{F4}" seria ALT+F4 no SendKeys; escapado, vira texto literal.
        Assert.AreEqual("{%}{{}F4{}}", SendKeysEscaper.Escape("%{F4}"));
    }

    [TestMethod]
    public void Escape_trata_texto_misto()
    {
        Assert.AreEqual(
            "Olá {(}teste{)} 100{%}",
            SendKeysEscaper.Escape("Olá (teste) 100%"));
    }
}
