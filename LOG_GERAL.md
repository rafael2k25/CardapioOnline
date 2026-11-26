# Log geral — Cardápio Online

**Atualizado em:** 26/11/2026

## O que é o sistema

O Cardápio Online é uma aplicação para administrar e publicar o catálogo de bebidas de estabelecimentos. A solução atual contém dois projetos ASP.NET Core MVC em .NET 8:

- **Admin** (`CardapioAdmin/CardapioAdmin`): painel com dashboard e CRUD legado de produtos e categorias. O CRUD usa Entity Framework Core e SQL Server.
- **Cliente** (`CardapioCliente/CardapioOnline`): aplicação MVC separada. No estado analisado, a página inicial ainda é a tela padrão do template e não consulta o catálogo.

O esquema SQL existente contém as tabelas `Categorias` e `Produtos`, incluindo uma chave estrangeira entre elas. O sistema ainda não está implementado como multi-loja: os modelos e controllers legados não aplicam escopo por `LojaId`.

## Arquitetura acordada

As decisões registradas nesta conversa são:

- Manter os projetos **Admin** e **Cliente** separados.
- Usar o Admin como origem dos dados e, futuramente, expor nele uma API pública somente de leitura para o Cliente.
- Preparar o sistema para várias lojas, com identidade por loja, autorização no servidor e dados associados a `LojaId`.
- Criar uma base nova para a arquitetura futura, sem alterar nem migrar os dados da base legada nesta etapa.
- Definir o nome e o slug da primeira loja posteriormente; ambos já foram definidos e cadastrados na etapa de autenticação.
- Desenvolver e validar os módulos em etapas, começando pela fundação.

## Trabalho realizado

### Análise inicial

- Revisados os projetos, controllers, modelos, configurações, views e o script SQL.
- Identificadas credenciais de banco em código/configurações e inconsistências na seleção da connection string. As credenciais não são reproduzidas neste documento.
- Verificado que o Admin ainda não tem autenticação/autorização configurada e que o Cliente ainda não está integrado aos dados do catálogo.
- O REA analisou o diretório de publicação local do Admin. Naquele artefato, reportou source maps com `sourcesContent` e um arquivo PDB. A análise era estática, não testou a aplicação hospedada e não constitui uma avaliação completa de segurança. Evidência REA da análise original: `ev_03d84bcb6bbabaddde519afcafe38605e74e1ffd99e2f2d93e695b6a39b16134`.

### Fundação multi-loja

- Criada a entidade `Loja` com nome, slug validado, URL de logo, estado ativo e data de criação UTC: [`CardapioAdmin/CardapioAdmin/Models/Loja.cs`](CardapioAdmin/CardapioAdmin/Models/Loja.cs).
- Criado `ApplicationDbContext` para o novo esquema: [`CardapioAdmin/CardapioAdmin/Data/ApplicationDbContext.cs`](CardapioAdmin/CardapioAdmin/Data/ApplicationDbContext.cs).
- Configurado índice único para o slug da loja e valores padrão no SQL Server.
- Criada a migration `InitialLoja`, que contém somente a tabela `Lojas`: [`CardapioAdmin/CardapioAdmin/Data/Migrations/20261126171947_InitialLoja.cs`](CardapioAdmin/CardapioAdmin/Data/Migrations/20261126171947_InitialLoja.cs).
- Adicionada uma fábrica de design-time para migrations: [`CardapioAdmin/CardapioAdmin/Data/ApplicationDbContextFactory.cs`](CardapioAdmin/CardapioAdmin/Data/ApplicationDbContextFactory.cs).
- Adicionado o manifesto local da ferramenta `dotnet-ef` 8.0.33: [`CardapioAdmin/CardapioAdmin/dotnet-tools.json`](CardapioAdmin/CardapioAdmin/dotnet-tools.json).
- Removidas as connection strings do `appsettings.json` e a conexão fixa do contexto legado. O Admin agora exige as configurações `ConnectionStrings:LegacyCardapio` e `ConnectionStrings:CardapioOnline` por User Secrets ou variáveis de ambiente: [`CardapioAdmin/CardapioAdmin/Program.cs`](CardapioAdmin/CardapioAdmin/Program.cs).
- Atualizadas as configurações do projeto para permitir User Secrets e adicionadas instruções de configuração e migrations: [`CardapioAdmin/CardapioAdmin/README.md`](CardapioAdmin/CardapioAdmin/README.md).
- Regenerados os artefatos locais de Release; a busca no workspace não encontrou novamente os padrões das credenciais anteriormente identificadas.
- Após confirmação somente-leitura, configurado `ConnectionStrings:CardapioOnline` em User Secrets para `(localdb)\MSSQLLocalDB` / `CardapioOnline`. A base `CardapioOnline` não existia nessa instância antes da aplicação; a base local `CardapioBebidas` também não existia. Nenhuma base legada remota foi acessada.
- Aplicada `InitialLoja` à nova base local. A verificação confirmou `Lojas`, `__EFMigrationsHistory` e o índice único `IX_Lojas_Slug`. A conexão `LegacyCardapio` continua sem configuração; não foi gravada nem usada.

### Autenticação administrativa e preparação multi-loja

- Integrado ASP.NET Core Identity ao `ApplicationDbContext`, usando chaves inteiras e vínculo obrigatório de cada usuário com uma loja (`LojaId`), com exclusão restrita para preservar integridade referencial.
- Criada e aplicada a migration `AddIdentityAndStoreUsers` exclusivamente à base nova local `CardapioOnline`, após confirmar o destino e verificar que `InitialLoja` estava aplicada e que não havia tabelas legadas de catálogo nessa base.
- Verificado no SQL Server LocalDB o histórico da migration, as tabelas principais do Identity, a FK `AspNetUsers.LojaId -> Lojas.Id` e a ausência das tabelas legadas `Categorias` e `Produtos`.
- Configurados os papéis `AdministradorSistema` e `AdministradorLoja`, uma claim assinada `loja_id`, o serviço `ICurrentLoja` e a política resource-based `StoreAccess`. Administradores de loja devem ser autorizados no servidor para o recurso da própria loja; administradores do sistema podem operar entre lojas.
- Implementados login por e-mail e senha, logout somente via POST com antiforgery, cookie administrativo `__Host-CardapioAdmin`, cookie antiforgery seguro, senha forte e bloqueio após tentativas inválidas.
- A autenticação tornou-se requisito padrão do painel. Os controllers legados de dashboard, categorias e produtos estão limitados ao papel `AdministradorSistema`; o CRUD permanece no contexto legado e não foi migrado nem liberado para administradores de loja.
- Criado o comando explícito `--bootstrap-admin=true`, sem cadastro público e sem migrações automáticas. Ele cria o primeiro administrador e, se necessário, a primeira loja somente a partir de configuração local.
- Bootstrap executado na nova base: criada a loja `NOVABASECARDAPIOONLINE` (`meu-cardapio-online`) e associada a conta administrativa `user92665`, com papel `AdministradorSistema`. O hash da senha foi confirmado no banco; a senha não foi lida nem registrada.
- Investigação da conexão legada: o `UserSecrets` do Admin e as variáveis de ambiente de usuário/máquina não contêm `ConnectionStrings:LegacyCardapio`; os arquivos de configuração atuais também não fornecem essa conexão.
- O script [`CardapioBebidas_MonsterASP.sql`](CardapioBebidas_MonsterASP.sql) seleciona `BancoCardapioDatabase` e menciona MonsterASP.NET. Isso é apenas evidência de nome de banco e contexto de hospedagem no script; não revela o servidor SQL nem credenciais e não confirma o destino atual.
- O arquivo `CardapioAdmin.csproj.user` seleciona o perfil HTTPS do IDE, mas não contém configuração de conexão legado.
- Tentativa controlada de inicialização confirmou que o Admin termina com o erro esperado de `ConnectionStrings:LegacyCardapio` ausente, antes de abrir qualquer conexão. Nenhum acesso ou alteração foi feito à base legada.
- Atualizado o README do Admin com os passos de configuração local, bootstrap e restrições dos controllers legados.
- Cookies de autenticação e antiforgery usam `__Host-` e `Secure` fora do ambiente Development; em Development usam nomes separados e seguem o esquema HTTP/HTTPS local.

## Validação feita

- `dotnet build` do Admin: concluído sem erros.
- `dotnet build` do Cliente: concluído sem erros.
- SQL da migration gerado e conferido: cria `Lojas` e o índice único de `Slug`, sem criar ou alterar `Produtos` e `Categorias`.
- `InitialLoja` aplicada à base nova local e verificada pelo histórico do EF e pelo catálogo do SQL Server LocalDB. Nenhuma migration foi aplicada à base legada.
- O REA não foi usado para configurar conexões nem executar a migration: essas operações foram feitas com User Secrets, EF Core e uma consulta de metadados SQL somente-leitura, pois REA não é uma ferramenta de provisionamento/migration do SQL Server.
- A migration `AddIdentityAndStoreUsers` foi aplicada com sucesso a `CardapioOnline` e suas tabelas, FK e histórico foram verificados.
- Build do Admin e build do Cliente concluídos sem avisos ou erros após as alterações.
- Smoke tests HTTP em Development passaram: página de login anônima `200` com token antiforgery; POST sem token `400`; credenciais inexistentes retornam a página de login genérica (`200`); rota protegida redireciona (`302`).
- Consulta somente-leitura confirmou a loja, a associação do usuário via `LojaId`, o papel `AdministradorSistema`, hash de senha existente e que as tabelas legadas de catálogo continuam ausentes na base nova.
- O login válido e o logout ainda não foram exercitados com a conta inicial; a senha permanece apenas com o usuário.
- A validação ponta a ponta de autenticação está bloqueada até confirmar a connection string correta do catálogo legado. O nome de base citado pelo script, isoladamente, não autoriza nem permite conectar.
- Não foi localizada uma suíte de testes automatizados nos projetos revisados.
- O histórico do Git não foi verificado. Como credenciais apareceram anteriormente em arquivos, elas devem ser rotacionadas mesmo após a limpeza do workspace.

## Estado e limitações atuais

- O contexto novo contém `Loja` e as tabelas Identity. Categorias e produtos continuam no contexto e nos controllers legados, ainda sem `LojaId` e sem isolamento por loja.
- O Cliente ainda não consome uma API; a API pública somente de leitura é uma etapa futura.
- A fundação de autenticação e autorização foi implementada e a primeira loja/conta administrativa foi criada. O ciclo real de login/logout ainda precisa ser validado.
- A política de acesso por loja existe como fundação; CRUD tenant-aware de categorias e produtos ainda não foi implementado. Esses controllers continuam restritos a `AdministradorSistema`.
- A configuração de desenvolvimento exige connection strings para a base legada e para a base nova. Somente a nova está configurada. O script legado indica `BancoCardapioDatabase`/MonsterASP.NET, mas o host e as credenciais ainda devem ser confirmados com o responsável pelo banco. As instruções estão no README do Admin.
- Somente `CardapioOnline` está configurada localmente. O Admin exige também `LegacyCardapio` para iniciar e atender os controllers legados; essa connection string ainda precisa ser fornecida/configurada sem alterar a base legada.
- A loja e o administrador iniciais foram definidos pelo responsável e criados na base nova; não foram inseridos dados de exemplo.
- O resultado REA citado corresponde ao artefato analisado originalmente; mudanças posteriores no pacote não foram reanalisadas pelo REA.

## Próximas etapas sugeridas

1. Confirmar com o responsável/provedor o servidor e a connection string vigente de `BancoCardapioDatabase`; configurar localmente sem compartilhar segredos nem executar migrations.
2. Com o destino confirmado, validar login, redirecionamento, dashboard protegido, logout POST com antiforgery e bloqueio após logout.
3. Implementar e testar CRUD tenant-aware de categorias, com consultas e alterações limitadas à loja no servidor.
4. Implementar produtos tenant-aware e validar relações, imagens, preços e disponibilidade.
5. Construir o painel da loja, depois a API pública somente de leitura e a integração do Cliente.
6. Antes da publicação, revisar autorização e isolamento, configuração de HTTPS, source maps e símbolos de depuração.
