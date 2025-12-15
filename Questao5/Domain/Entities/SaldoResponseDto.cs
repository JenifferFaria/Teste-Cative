namespace Questao5.Domain.Entities
{
    public class SaldoResponseDto
    {
        public int Numero { get; set; }
        public string Nome { get; set; } = default!;
        public DateTimeOffset DataHoraConsulta { get; set; }
        public decimal Saldo { get; set; }
    }
}
