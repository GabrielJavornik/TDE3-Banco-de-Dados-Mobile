using System.Globalization;

namespace Loja.Core;

public sealed class RegraNegocioException(string message) : Exception(message);

public static class Validacao
{
    public const long MaxPreco = 9_999_999_999;
    public const long MaxTotal = 999_999_999_999;
    public const int MaxQuantidade = 1_000_000;

    public static string Texto(string? texto, string campo, int limite = 50)
    {
        string valor = texto?.Trim() ?? "";
        if (valor.Length == 0 || valor.Length > limite)
            throw new RegraNegocioException($"{campo} deve ter de 1 a {limite} caracteres.");
        return valor;
    }

    public static long Rg(string? texto)
    {
        string valor = texto?.Trim() ?? "";
        if (valor.Length is < 1 or > 10 || !valor.All(char.IsAsciiDigit) ||
            !long.TryParse(valor, out long rg) || rg <= 0)
            throw new RegraNegocioException("Informe um RG numérico com até 10 dígitos, maior que zero.");
        return rg;
    }

    public static string Telefone(string? texto)
    {
        string valor = texto?.Trim() ?? "";
        if (valor.Any(c => !char.IsAsciiDigit(c) && c != ' ' && c != '(' && c != ')' && c != '-'))
            throw new RegraNegocioException("Telefone deve conter somente números, espaços, parênteses ou hífen.");
        string digitos = new(valor.Where(char.IsAsciiDigit).ToArray());
        if (digitos.Length is < 10 or > 14)
            throw new RegraNegocioException("Informe um telefone com 10 a 14 dígitos.");
        return digitos;
    }

    public static long Preco(string? texto)
    {
        string valor = texto?.Trim() ?? "";
        if (valor.Length == 0 || valor.Count(c => c is ',' or '.') > 1 ||
            valor.Any(c => !char.IsAsciiDigit(c) && c != ',' && c != '.') ||
            !decimal.TryParse(valor.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal preco) || preco <= 0 ||
            decimal.Round(preco, 2) != preco || preco > MaxPreco / 100m)
            throw new RegraNegocioException("Informe um preço maior que zero, com até duas casas decimais e sem separador de milhar.");
        return (long)(preco * 100);
    }

    public static int Inteiro(string? texto, string campo, bool aceitarZero = false)
    {
        string valor = texto?.Trim() ?? "";
        if (!int.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out int numero) ||
            numero < (aceitarZero ? 0 : 1))
            throw new RegraNegocioException($"{campo} deve ser um número inteiro {(aceitarZero ? "maior ou igual a zero" : "maior que zero")}.");
        if (!aceitarZero && numero > MaxQuantidade)
            throw new RegraNegocioException($"{campo} deve ser menor ou igual a {MaxQuantidade:N0}.");
        return numero;
    }

    public static void Id(int id, string campo)
    {
        if (id <= 0) throw new RegraNegocioException($"Selecione {campo}.");
    }

    public static string Data(DateTime data)
    {
        if (data.Date < new DateTime(1900, 1, 1) || data.Date > DateTime.Today)
            throw new RegraNegocioException("A data da compra deve estar entre 01/01/1900 e hoje.");
        return data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static void Quantidade(int quantidade)
    {
        if (quantidade < 1 || quantidade > MaxQuantidade)
            throw new RegraNegocioException($"A quantidade deve ser de 1 a {MaxQuantidade:N0}.");
    }
}
