// Importa a biblioteca de asserções fluentes (Should(), BeGreaterThan(), etc.)
using FluentAssertions;
// Importa o DTO de request usado no POST /Artistas
using ScreenSound.API.Requests;
// Importa o DTO de response retornado pelos endpoints de Artistas
using ScreenSound.API.Response;
// Importa a ApiFactory que sobe a API de teste in-process (TestServer)
using ScreenSound.API.Tests.Fixtures;
// Importa tipos utilitários do .NET (Guid, etc.)
using System;
// Importa os códigos de status HTTP (OK, etc.) usados nas asserções
using System.Net;
// Importa o HttpClient para chamadas HTTP contra o TestServer
using System.Net.Http;
// Importa extensões para (de)serializar JSON diretamente no HttpClient
using System.Net.Http.Json;
// Importa tipos assíncronos (Task, async/await)
using System.Threading.Tasks;

// Define o namespace onde residem os testes de integração
namespace ScreenSound.API.Tests.Integration;

// Marca a classe como suíte de testes do NUnit e categoriza como "POST"
[TestFixture, Category("POST")]
// Classe de testes focada no verbo POST dos endpoints de Artistas
public class ArtistasPostTests
{
    // Campo para a fábrica que inicializa a aplicação de teste (host in-process)
    private ApiFactory _factory = null!;
    // Cliente HTTP conectado ao TestServer para realizar as chamadas
    private HttpClient _client = null!;

    // Executa antes de cada teste individual, garantindo isolamento de estado
    [SetUp]
    public void SetUp()
    {
        // Instancia uma ApiFactory; cada instância usa um DB InMemory único (isolado)
        _factory = new ApiFactory();         // DB InMemory único p/ este teste
        // Cria um HttpClient acoplado ao host de teste
        _client = _factory.CreateClient();
    }

    // Executa após cada teste individual para liberar recursos alocados
    [TearDown]
    public void TearDown()
    {
        // Tenta descartar o HttpClient (seguro mesmo se já estiver nulo/descartado)
        try { _client?.Dispose(); } catch { }
        // Tenta descartar a factory (encerra o host de teste)
        try { _factory?.Dispose(); } catch { }
    }

    // Helper: retorna uma string base64 representando alguns bytes de um "jpeg" fictício
    private static string B64() =>
        // Converte um pequeno array de bytes em base64 (suficiente para o fluxo do endpoint)
        Convert.ToBase64String(new byte[] { 255, 216, 255, 224, 0, 0, 0 }); // bytes "jpeg" dummy

    // Helper: busca um artista pelo nome usando GET /Artistas/{nome}; retorna null se 404
    private async Task<ArtistaResponse?> GetByNomeAsync(string nome)
    {
        // Executa a chamada GET escapando o nome para URL
        var resp = await _client.GetAsync($"/Artistas/{Uri.EscapeDataString(nome)}");
        // Se o status não for 200, retorna null (não encontrado ou outro erro)
        if (resp.StatusCode != HttpStatusCode.OK) return null;
        // Desserializa o corpo JSON para ArtistaResponse
        return await resp.Content.ReadFromJsonAsync<ArtistaResponse>();
    }

    // Caso de teste: POST deve retornar 200 e efetivamente persistir o artista
    [Test]
    public async Task POST_Artistas_deve_retornar_200_e_persistir()
    {
        // Gera um nome único para evitar colisões entre execuções em paralelo
        var nome = $"Novo_{Guid.NewGuid():N}";
        // Monta o corpo do POST com nome, bio e "foto" em base64
        var req = new ArtistaRequest(nome, "Bio", B64());

        // Executa o POST /Artistas
        var post = await _client.PostAsJsonAsync("/Artistas", req);
        // Verifica se o endpoint respondeu 200 OK
        post.StatusCode.Should().Be(HttpStatusCode.OK);

        // Busca o recurso recém-criado por nome para confirmar persistência
        var created = await GetByNomeAsync(nome);
        // Garante que o GET retornou um objeto
        created.Should().NotBeNull();
        // O Id deve ter sido gerado (maior que zero)
        created!.Id.Should().BeGreaterThan(0);
        // Confere se o nome persistido é o mesmo do request
        created.Nome.Should().Be(nome);
        // Confere se a bio persistida é a esperada
        created.Bio.Should().Be("Bio");
        // O endpoint deve ter salvo/gerado um caminho de foto
        created.FotoPerfil.Should().NotBeNullOrEmpty();
        // E esse caminho deve apontar para a pasta esperada (sem validar o timestamp)
        created.FotoPerfil!.Should().StartWith("/FotosPerfil/");
    }
}
