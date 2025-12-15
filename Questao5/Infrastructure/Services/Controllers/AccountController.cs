using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Questao5.Domain.Entities;
using Questao5.Domain.Enumerators;
using Questao5.Domain.Enums;
using Questao5.Infrastructure.Sqlite;

namespace Questao5.Infrastructure.Services.Controllers
{
    [ApiController]
    [Route("api/conta-corrente")]
    public class AccountController : ControllerBase
    {
        private readonly DatabaseConfig _databaseConfig;

        public AccountController(DatabaseConfig databaseConfig)
        {
            _databaseConfig = databaseConfig;
        }

        private SqliteConnection CreateConnection()
            => new SqliteConnection(_databaseConfig.Name);

        [HttpPost("movimentos")]
        [ProducesResponseType(typeof(MovimentoResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Movimentar([FromBody] MovimentoRequestDto request)
        {
            // INVALID_TYPE
            if (!Enum.IsDefined(typeof(TipoMovimentoEnum), request.TipoMovimento))
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INVALID_TYPE.ToString(),
                    Mensagem = "Tipo de movimento inválido. Use 'C' para crédito ou 'D' para débito."
                });
            }

            // INVALID_VALUE
            if (request.Valor <= 0)
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INVALID_VALUE.ToString(),
                    Mensagem = "O valor informado deve ser maior que 0."
                });
            }

            using var conn = CreateConnection();

            // INVALID_ACCOUNT / INACTIVE_ACCOUNT
            const string sqlConta = @"
                SELECT idcontacorrente as Id, ativo as Ativo
                FROM contacorrente
                WHERE idcontacorrente = @IdContaCorrente;
            ";

            var conta = await conn.QueryFirstOrDefaultAsync<(string? Id, long Ativo)>(
                sqlConta, new { request.IdContaCorrente });

            if (conta.Id is null)
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INVALID_ACCOUNT.ToString(),
                    Mensagem = "Conta corrente não cadastrada."
                });
            }

            if (conta.Ativo != 1)
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INACTIVE_ACCOUNT.ToString(),
                    Mensagem = "Conta corrente está inativa e não pode receber movimentação."
                });
            }

            var idMovimento = Guid.NewGuid().ToString().ToUpperInvariant();
            var dataMovimento = DateTime.Now.ToString("dd/MM/yyyy");

            const string sqlInsert = @"
                INSERT INTO movimento (idmovimento, idcontacorrente, datamovimento, tipomovimento, valor)
                VALUES (@IdMovimento, @IdContaCorrente, @DataMovimento, @TipoMovimento, @Valor);
            ";

            await conn.ExecuteAsync(sqlInsert, new
            {
                IdMovimento = idMovimento,
                IdContaCorrente = request.IdContaCorrente,
                DataMovimento = dataMovimento,
                TipoMovimento = request.TipoMovimento.ToString(),
                Valor = request.Valor
            });

            return Ok(new MovimentoResponseDto { IdMovimento = idMovimento });
        }

        [HttpGet("{idContaCorrente}/saldo")]
        [ProducesResponseType(typeof(SaldoResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ConsultarSaldo([FromRoute] string idContaCorrente)
        {
            using var conn = CreateConnection();

            // INVALID_ACCOUNT / INACTIVE_ACCOUNT + pegar dados da conta
            const string sqlConta = @"
                SELECT idcontacorrente as Id, numero as Numero, nome as Nome, ativo as Ativo
                FROM contacorrente
                WHERE idcontacorrente = @IdContaCorrente;
            ";

            var conta = await conn.QueryFirstOrDefaultAsync<(string? Id, int Numero, string Nome, long Ativo)>(
                sqlConta, new { IdContaCorrente = idContaCorrente });

            if (conta.Id is null)
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INVALID_ACCOUNT.ToString(),
                    Mensagem = "Conta corrente não cadastrada."
                });
            }

            if (conta.Ativo != 1)
            {
                return BadRequest(new ErrorResponseDto
                {
                    Tipo = ErrorTypeEnum.INACTIVE_ACCOUNT.ToString(),
                    Mensagem = "Conta corrente está inativa e não pode consultar saldo."
                });
            }

            // saldo = creditos - debitos
            const string sqlSaldo = @"
                SELECT
                  COALESCE(SUM(CASE WHEN tipomovimento = 'C' THEN valor ELSE 0 END), 0) as TotalCreditos,
                  COALESCE(SUM(CASE WHEN tipomovimento = 'D' THEN valor ELSE 0 END), 0) as TotalDebitos
                FROM movimento
                WHERE idcontacorrente = @IdContaCorrente;
            ";

            var totals = await conn.QueryFirstAsync<(decimal TotalCreditos, decimal TotalDebitos)>(
                sqlSaldo, new { IdContaCorrente = idContaCorrente });

            var saldo = totals.TotalCreditos - totals.TotalDebitos;

            return Ok(new SaldoResponseDto
            {
                Numero = conta.Numero,
                Nome = conta.Nome,
                DataHoraConsulta = DateTimeOffset.Now,
                Saldo = saldo
            });
        }
    }
}
