// Para uso da biblioteca externa Newtonsoft.Json usada para desserialização. Converte o texto JSON em objetos C# manipuláveis, exige a instalação via 'dotnet add package'.
using Newtonsoft.Json;


public class Program
{
    private static readonly HttpClient client = new HttpClient();
    private const string BaseUrl = "https://jsonmock.hackerrank.com/api/football_matches";

    // Classe que mapeia os dados de uma única partida
    public class Match
    {
        public string team1 { get; set; } = null!;
        public string team2 { get; set; } = null!;
        public string team1goals { get; set; } = null!;
        public string team2goals { get; set; } = null!;
    }

    // Classe que mapeia a estrutura de metadados da resposta da API
    public class RootObject
    {
        public int total_pages { get; set; }
        public List<Match> data { get; set; } = null!;
    }

    public static void Main()
    {
        string teamName = "Paris Saint-Germain";
        int year = 2013;
        int totalGoals = getTotalScoredGoals(teamName, year);

        Console.WriteLine("Team " + teamName + " scored " + totalGoals.ToString() + " goals in " + year);

        teamName = "Chelsea";
        year = 2014;
        totalGoals = getTotalScoredGoals(teamName, year);

        Console.WriteLine("Team " + teamName + " scored " + totalGoals.ToString() + " goals in " + year);

        // Output expected:
        // Team Paris Saint - Germain scored 109 goals in 2013
        // Team Chelsea scored 92 goals in 2014
    }

    // Assinatura síncrona obrigatória. Esta função não pode ser 'async'.
    public static int getTotalScoredGoals(string team, int year)
    {
        return Task.Run(() => GetTotalGoalsAsync(team, year)).GetAwaiter().GetResult();
    }
    
    // Coordenação das buscas
    private static async Task<int> GetTotalGoalsAsync(string team, int year)
    {
        int totalGoals = 0;

        // Codificação do nome do time para uso na URL ("Paris%20Saint-Germain")
        string encodedTeam = Uri.EscapeDataString(team);

        // Buscar como team1
        totalGoals += await GetGoalsByRole(year, "team1", encodedTeam, "team1goals");

        // Buscar como team2
        totalGoals += await GetGoalsByRole(year, "team2", encodedTeam, "team2goals");

        return totalGoals;
    }

    // Lógica de paginação, requisição e soma de gols
    private static async Task<int> GetGoalsByRole(int year, string teamRoleParam, string teamName, string goalsParam)
    {
        int currentGoals = 0;
        int currentPage = 1;
        int totalPages = 1;

        while (currentPage <= totalPages)
        {
            string url = $"{BaseUrl}?year={year}&{teamRoleParam}={teamName}&page={currentPage}";

            try
            {
                // Requisição
                HttpResponseMessage response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                string responseBody = await response.Content.ReadAsStringAsync();

                // Desserialização
                var root = JsonConvert.DeserializeObject<RootObject>(responseBody);

                if (root == null || root.data == null) break;

                // Define o limite de páginas na primeira chamada
                if (currentPage == 1)
                {
                    totalPages = root.total_pages;
                }

                // Soma dos Gols
                foreach (var match in root.data)
                {
                    // Pega o campo de gols correto
                    string goalsString = (goalsParam == "team1goals") ? match.team1goals : match.team2goals;

                    // Converte e soma
                    if (int.TryParse(goalsString, out int goals))
                    {
                        currentGoals += goals;
                    }
                }

                currentPage++;
            }
            catch (Exception e)
            {
                // Tratamento de erro
                Console.WriteLine($"Erro ao buscar dados na função {teamRoleParam}: {e.Message}");
                return 0;
            }
        }

        return currentGoals;
    }

}