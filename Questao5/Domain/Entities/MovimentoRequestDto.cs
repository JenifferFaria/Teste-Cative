using Questao5.Domain.Enums;

namespace Questao5.Domain.Entities
{
    public class MovimentoRequestDto
    {
        public string IdRequisicao { get; set; } = default!;
        public string IdContaCorrente { get; set; } = default!;
        public decimal Valor { get; set; }
        public TipoMovimentoEnum TipoMovimento { get; set; }
    }
}
