// Importa a biblioteca de asserções fluentes para testes (Should(), Be(), etc.)
using FluentAssertions;
// Importa o DTO de request usado no POST /Artistas
using ScreenSound.API.Requests;
// Importa o DTO de response retornado pelos endpoints de Artistas
using ScreenSound.API.Response;
// Importa a ApiFactory que sobe a API de teste in-process
using ScreenSound.API.Tests.Fixtures;
// Importa tipos básicos do .NET (Guid, etc.)
using System;
// Importa enums/códigos HTTP (OK, NoContent, NotFound…)
using System.Net;
// Importa o HttpClient para chamadas HTTP
using System.Net.Http;
// Importa extensões para (de)serializar JSON em HttpClient
using System.Net.Http.Json;
// Importa recursos de programação assíncrona
using System.Threading.Tasks;

// Define o namespace dos testes de integração
namespace ScreenSound.API.Tests.Integration;

// Marca a classe como suíte de testes do NUnit e categoriza como "DELETE"
[TestFixture, Category("DELETE")]
// Declara a classe de testes para o verbo DELETE dos endpoints de Artistas
public class ArtistasDeleteTests
{
    // Campo para a fábrica que sobe o host de teste (TestServer)
    private ApiFactory _factory = null!;
    // HttpClient para chamar a API hospedada pela factory
    private HttpClient _client = null!;

    // Executa antes de cada teste, criando um host limpo (DB InMemory isolado) e um cliente HTTP
    [SetUp]
    public void SetUp()
    {
        // Instancia uma ApiFactory (sobe o app em ambiente "Testing" com InMemory)
        _factory = new ApiFactory();
        // Cria um HttpClient ligado ao TestServer
        _client = _factory.CreateClient();
    }

    // Executa após cada teste, garantindo liberação dos recursos
    [TearDown]
    public void TearDown()
    {
        // Tenta descartar o HttpClient (sem falhar caso já esteja nulo/descartado)
        try { _client?.Dispose(); } catch { }
        // Tenta descartar a factory (encerra o host de teste)
        try { _factory?.Dispose(); } catch { }
    }

    // Helper: gera uma string base64 com alguns bytes que simulam um "jpeg" mínimo
    private static string B64() =>
        Convert.ToBase64String(new byte[] { 255, 216, 255, 224, 0, 0, 0 });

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
        var get = await _client.GetAsync($"/Artistas/{Uri.EscapeDataString(nome)}");
        // Confere que o GET retornou 200 OK
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        // Desserializa o corpo da resposta para ArtistaResponse
        var body = await get.Content.ReadFromJsonAsync<ArtistaResponse>();
        // Garante que o corpo não é nulo
        body.Should().NotBeNull();
        // Retorna o artista obtido (o "!" indica que o valor foi verificado acima)
        return body!;
    }

    // Caso de sucesso: DELETE deve retornar 204 quando o artista existe
    [Test]
    public async Task DELETE_Artistas_deve_retornar_204_quando_existe()
    {
        // Arrange: cria um artista temporário que será deletado
        var existente = await CriarAsync($"Del_{Guid.NewGuid():N}");

        // Act: chama DELETE /Artistas/{id} para remover o artista criado
        var del = await _client.DeleteAsync($"/Artistas/{existente.Id}");
        // Assert: status 204 NoContent indica remoção bem-sucedida
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Assert extra: após deletar, o GET por nome deve retornar 404 NotFound
        var get = await _client.GetAsync($"/Artistas/{Uri.EscapeDataString(existente.Nome)}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // Caso de erro: DELETE deve retornar 404 quando o artista não existe
    [Test]
    public async Task DELETE_Artistas_quando_inexistente_deve_retornar_404()
    {
        // Act: tenta deletar um ID muito alto (praticamente garantido inexistente)
        var del = await _client.DeleteAsync("/Artistas/2147483647");
        // Assert: a API deve responder 404 NotFound
        del.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
