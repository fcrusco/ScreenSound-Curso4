// Importa a biblioteca de asserções fluentes (Should(), Be(), etc.) para tornar os testes legíveis
using FluentAssertions;
// Importa o DTO de request usado no POST/PUT dos artistas
using ScreenSound.API.Requests;
// Importa o DTO de response retornado pelos endpoints de Artistas
using ScreenSound.API.Response;
// Importa a ApiFactory que sobe a API de teste in-process (TestServer)
using ScreenSound.API.Tests.Fixtures;
// Importa tipos utilitários do .NET (Guid, etc.)
using System;
// Importa os códigos de status HTTP (OK, NotFound, etc.) usados nas asserções
using System.Net;
// Importa o HttpClient para realizar chamadas HTTP contra o TestServer
using System.Net.Http;
// Importa extensões para (de)serializar JSON diretamente no HttpClient
using System.Net.Http.Json;
// Importa tipos assíncronos (Task, async/await)
using System.Threading.Tasks;

// Define o namespace onde residem os testes de integração
namespace ScreenSound.API.Tests.Integration;

// Marca a classe como suíte de testes do NUnit e categoriza como "PUT"
[TestFixture, Category("PUT")]
// Classe de testes focada no verbo PUT dos endpoints de Artistas
public class ArtistasPutTests
{
    // Campo para a fábrica que inicializa a aplicação de teste (host in-process)
    private ApiFactory _factory = null!;
    // Cliente HTTP conectado ao TestServer para realizar as chamadas
    private HttpClient _client = null!;

    // Executa antes de cada teste individual, garantindo isolamento de estado
    [SetUp]
    public void SetUp()
    {
        // Instancia uma ApiFactory (cada instância usa um DB InMemory único)
        _factory = new ApiFactory();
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
        Convert.ToBase64String(new byte[] { 255, 216, 255, 224, 0, 0, 0 });

    // Helper: busca um artista pelo nome usando GET /Artistas/{nome}; retorna null se não for 200
    private async Task<ArtistaResponse?> GetByNomeAsync(string nome)
    {
        // Executa a chamada GET escapando o nome para URL
        var resp = await _client.GetAsync($"/Artistas/{Uri.EscapeDataString(nome)}");
        // Se o status não for 200, retorna null (não encontrado ou outro erro)
        if (resp.StatusCode != HttpStatusCode.OK) return null;
        // Desserializa o corpo JSON para ArtistaResponse
        return await resp.Content.ReadFromJsonAsync<ArtistaResponse>();
    }

    // Helper: cria um artista via POST e retorna o ArtistaResponse obtido via GET por nome
    private async Task<ArtistaResponse> CriarAsync(string nome, string bio = "Bio")
    {
        // Monta o corpo da requisição de criação de artista
        var req = new ArtistaRequest(nome, bio, B64());
        // Executa o POST /Artistas
        var post = await _client.PostAsJsonAsync("/Artistas", req);
        // Garante que a criação retornou 200 OK
        post.StatusCode.Should().Be(HttpStatusCode.OK);

        // Busca o artista recém-criado pelo nome (GET /Artistas/{nome})
        var created = await GetByNomeAsync(nome);
        // Garante que o GET retornou um objeto válido
        created.Should().NotBeNull();
        // Retorna o artista obtido (o "!" indica que o valor foi verificado acima)
        return created!;
    }

    // Caso de sucesso: PUT deve retornar 200 e atualizar os campos do artista existente
    [Test]
    public async Task PUT_Artistas_deve_retornar_200_e_atualizar_campos()
    {
        // Arrange: cria um artista temporário que será atualizado
        var original = await CriarAsync($"Art_{Guid.NewGuid():N}");
        // Define um novo nome para atualizar
        var novoNome = original.Nome + "_upd";
        // Define uma nova bio para atualizar
        var novaBio = "Bio atualizada";
        // Monta o corpo da requisição de edição com o Id existente
        var editReq = new ArtistaRequestEdit(original.Id, novoNome, novaBio, null);

        // Act: chama PUT /Artistas para atualizar os dados
        var put = await _client.PutAsJsonAsync("/Artistas", editReq);
        // Assert: o endpoint deve responder 200 OK
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        // Assert extra: o GET por novo nome deve refletir as mudanças
        var after = await GetByNomeAsync(novoNome);
        // Deve existir
        after.Should().NotBeNull();
        // O Id deve permanecer o mesmo
        after!.Id.Should().Be(original.Id);
        // O nome deve ser o novo nome informado
        after.Nome.Should().Be(novoNome);
        // A bio deve ser a nova bio informada
        after.Bio.Should().Be(novaBio);

        // Assert final: o GET pelo nome antigo deve retornar 404 (não deve existir mais com o nome antigo)
        var antigo = await _client.GetAsync($"/Artistas/{Uri.EscapeDataString(original.Nome)}");
        antigo.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // Caso de erro: PUT deve retornar 404 quando o artista a ser atualizado não existe
    [Test]
    public async Task PUT_Artistas_quando_inexistente_deve_retornar_404()
    {
        // Arrange: monta uma edição com um Id inexistente
        var edit = new ArtistaRequestEdit(999_999, "Ninguem", "Sem bio", null);
        // Act: envia o PUT para a API
        var resp = await _client.PutAsJsonAsync("/Artistas", edit);
        // Assert: a API deve responder 404 NotFound
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
