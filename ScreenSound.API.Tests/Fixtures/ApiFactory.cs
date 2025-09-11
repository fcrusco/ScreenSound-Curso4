// Importa APIs para manipulação de arquivos e diretórios (Path, Directory, File, etc.)
// Importa tipos para configurar o host web (IWebHostBuilder, IHostEnvironment, etc.)
using Microsoft.AspNetCore.Hosting;
// Importa a infraestrutura de testes de integração (WebApplicationFactory<TestServer>)
using Microsoft.AspNetCore.Mvc.Testing;
// Importa o núcleo do Entity Framework para registrar e usar DbContext
using Microsoft.EntityFrameworkCore;
// Importa APIs de injeção de dependência (IServiceCollection, ServiceProvider)
using Microsoft.Extensions.DependencyInjection;
// Importa tipos do ambiente de hospedagem (IHostEnvironment)
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestPlatform.TestHost;
// Importa o DbContext da aplicação (ScreenSoundContext)
using ScreenSound.Banco;
// Importa as entidades do domínio (Artista, etc.)
using ScreenSound.Modelos;
using System.IO;
// Importa extensões LINQ para consultar e filtrar coleções (Where, Any, ToList, etc.)
using System.Linq;

// Define o namespace dos artefatos de teste (organização do código)
namespace ScreenSound.API.Tests.Fixtures;

// Declara a classe de fábrica que cria um host de teste da API
// Herda de WebApplicationFactory<Program> para subir a aplicação in-process com TestServer
public class ApiFactory : WebApplicationFactory<Program>
{
    // Sobrescreve o ponto de configuração do host de teste
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Força o ambiente "Testing" (permite configs específicas para testes)
        builder.UseEnvironment("Testing");

        // Permite alterar/adição de serviços no container de DI da aplicação durante os testes
        builder.ConfigureServices(services =>
        {
            // ----- REMOÇÃO DO CONTEXTO REAL -----

            // Seleciona todos os registros do container cujo ServiceType é DbContextOptions<ScreenSoundContext>
            // (são as opções do EF originalmente configuradas para SQL Server)
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ScreenSoundContext>))
                .ToList();
            // Remove cada registro encontrado para que possamos registrar o InMemory no lugar
            foreach (var r in toRemove) services.Remove(r);

            // ----- REGISTRO DO EF INMEMORY -----

            // Adiciona o ScreenSoundContext usando o provedor InMemory (banco em memória para testes)
            services.AddDbContext<ScreenSoundContext>(opts =>
            {
                // Define o nome lógico do "banco" em memória (compartilhado por esta instância do host)
                opts.UseInMemoryDatabase("ScreenSoundTestDb");
            });

            // ----- PREPARAÇÃO (SEED + WWWROOT) -----

            // Constrói um ServiceProvider temporário para executar ações de inicialização/seed
            var sp = services.BuildServiceProvider();
            // Cria um escopo para resolver serviços com tempo de vida scoped (como o DbContext)
            using var scope = sp.CreateScope();
            // Resolve uma instância do DbContext a partir do escopo
            var db = scope.ServiceProvider.GetRequiredService<ScreenSoundContext>();
            // Resolve o ambiente de hospedagem para descobrir o ContentRootPath
            var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();

            // Garante que o "banco" InMemory esteja criado/pronto para uso
            db.Database.EnsureCreated();

            // Monta o caminho absoluto da pasta usada pelo endpoint de upload de foto de perfil
            var fotosDir = Path.Combine(env.ContentRootPath, "wwwroot", "FotosPerfil");
            // Cria a pasta (e pais) caso ainda não exista
            Directory.CreateDirectory(fotosDir);

            // Caso ainda não existam artistas no "banco", insere um seed mínimo para os testes de GET
            if (!db.Artistas.Any())
            {
                // Adiciona um artista de exemplo com caminho fictício de foto
                db.Artistas.Add(new Artista("Djavan", "MPB") { FotoPerfil = "/FotosPerfil/djavan.jpg" });
                // Adiciona outro artista de exemplo
                db.Artistas.Add(new Artista("Elis Regina", "MPB") { FotoPerfil = "/FotosPerfil/elis.jpg" });
                // Persiste as mudanças no contexto InMemory
                db.SaveChanges();
            }
        });
    }
}
