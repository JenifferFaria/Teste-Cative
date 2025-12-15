using System.Globalization;

namespace Questao1
{
    class ContaBancaria
    {
        // Atributos (Propriedades)
        public int numero { get; private set; }
        public string titular { get; set; }
        public decimal saldo { get; private set; }
        private const decimal taxa = 3.50m;

        // CONSTRUTORES
        public ContaBancaria(int numero, string titular)
        {
            this.numero = numero;
            this.titular = titular;
            this.saldo = 0.0m;
        }

        public ContaBancaria(int numero, string titular, double depositoInicial) : this(numero, titular)
        {
            Deposito(depositoInicial);
        }
        
        // Método Deposito
        public void Deposito(double quantia)
        {
            decimal valor = (decimal)quantia;
            if (valor > 0)
            {
                saldo += valor;
            }
        }

        // Método Saque
        public void Saque(double quantia)
        {
            decimal valorSaque = (decimal)quantia;
            decimal debitoTotal = valorSaque + taxa;

            if (valorSaque > 0)
            {
                saldo -= debitoTotal;
            }
        }

        // Método ToString()
        public override string ToString()
        {
            return "Conta "
            + numero
            + ", Titular: "
            + titular
            + ", Saldo: $ "
            + saldo.ToString("F2", CultureInfo.InvariantCulture);
        }
    }
}