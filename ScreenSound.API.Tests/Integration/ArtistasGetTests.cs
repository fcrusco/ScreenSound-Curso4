// Importa a biblioteca de asserções fluentes (Should(), Be(), etc.) para tornar os testes mais legíveis
using FluentAssertions;
// Importa a ApiFactory que sobe a API de teste in-process (TestServer)
using ScreenSound.API.Tests.Fixtures;
// Importa coleções genéricas, como List<T>, usadas para desserializar listas de resposta
using System.Collections.Generic;
// Importa os códigos de status HTTP (OK, NotFound, etc.) usados nas asserções
using System.Net;
// Importa o HttpClient para realizar chamadas HTTP contra o TestServer
using System.Net.Http;
// Importa extensões para (de)serializar JSON diretamente no HttpClient
using System.Net.Http.Json;
// Importa tipos assíncronos (Task, async/await)
using System.Threading.Tasks;

// Define o namespace onde ficam os testes de integração
namespace ScreenSound.API.Tests.Integration;

// Indica ao NUnit que esta classe contém testes ([TestFixture])
[TestFixture]
// Classe de testes focada nos endpoints GET de Artistas (somente leitura)
public class ArtistasGetTests
{
    // Referência para a fábrica que inicializa a aplicação de teste (host in-process)
    private ApiFactory _factory = null!;
    // Cliente HTTP ligado ao TestServer, usado para chamar os endpoints
    private HttpClient _client = null!;

    // DTO simples para desserializar o corpo das respostas de Artistas (evita depender do assembly da API)
    public class ArtistaDto
    {
        // Identificador do artista retornado pela API
        public int Id { get; set; }
        // Nome do artista
        public string? Nome { get; set; }
        // Biografia do artista
        public string? Bio { get; set; }
        // Caminho da foto de perfil (servido pelo StaticFiles)
        public string? FotoPerfil { get; set; }
    }

    // Executa uma única vez antes de todos os testes desta classe (inicialização mais rápida para cenários de leitura)
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        // Sobe a aplicação de teste (ambiente "Testing", EF InMemory, seed configurado pela ApiFactory)
        _factory = new ApiFactory();
    }

    // Executa antes de cada teste: cria um HttpClient novo (isolamento entre casos)
    [SetUp]
    public void SetUp()
    {
        // Cria um cliente HTTP conectado ao host de teste
        _client = _factory.CreateClient();
    }

    // Executa após cada teste: descarta o HttpClient atual
    [TearDown]
    public void TearDown()
    {
        // Libera recursos de rede do cliente HTTP
        _client.Dispose();
    }

    // Executa uma única vez após todos os testes desta classe: encerra a aplicação de teste
    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        // Descarta a factory (encerra o host/test server)
        _factory.Dispose();
    }

    // Caso de teste: a rota GET /Artistas deve retornar 200 e uma lista com itens
    [Test]
    public async Task GET_Artistas_deve_retornar_200_e_lista_com_itens()
    {
        // Act: realiza a chamada GET na rota de listagem
        var resp = await _client.GetAsync("/Artistas");

        // Assert: verifica que o status HTTP é 200 OK
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Desserializa o corpo como lista de ArtistaDto
        var lista = await resp.Content.ReadFromJsonAsync<List<ArtistaDto>>();
        // A lista não pode ser nula
        lista.Should().NotBeNull();
        // Deve conter pelo menos um item (dependendo do seed da ApiFactory)
        lista!.Count.Should().BeGreaterThan(0);
        // Deve conter “Djavan” quando o seed padrão está ativo
        lista.Should().Contain(a => a.Nome == "Djavan"); // depende do seed da ApiFactory
    }

    // Caso de teste: GET por nome existente deve retornar 200 e o objeto correspondente
    [Test]
    public async Task GET_Artistas_por_nome_existente_deve_retornar_200()
    {
        // Act: chama a rota GET /Artistas/{nome} para um nome que existe no seed
        var resp = await _client.GetAsync("/Artistas/Djavan");

        // Assert: resposta deve ser 200 OK
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Desserializa o corpo como ArtistaDto
        var body = await resp.Content.ReadFromJsonAsync<ArtistaDto>();
        // Garante que não é nulo
        body.Should().NotBeNull();
        // Confirma que o nome retornado é “Djavan”
        body!.Nome.Should().Be("Djavan");
    }

    // Caso de teste: GET por nome inexistente deve retornar 404 NotFound
    [Test]
    public async Task GET_Artistas_por_nome_inexistente_deve_retornar_404()
    {
        // Act: chama a rota com um nome que não existe
        var resp = await _client.GetAsync("/Artistas/NAO-EXISTE");
        // Assert: deve retornar 404 NotFound
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
