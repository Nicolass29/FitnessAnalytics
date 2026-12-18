# Ritmado

Aplicação web para acompanhar peso, medidas corporais, alimentação e treinos. Cada conta tem seu próprio histórico. O frontend em React consulta a API ASP.NET Core, que usa Identity para autenticação e PostgreSQL para persistência.

![Dashboard com indicadores e gráfico de evolução do peso](docs/imagens/dashboard.png)

## O que você pode acompanhar

| Tela | Recursos |
| --- | --- |
| Início | Ficha de exemplo interativa para registrar uma série e consultar a carga na sessão seguinte |
| Dashboard | Peso recente, metas de calorias e proteína e dias com treino nos últimos 30 dias |
| Peso e medidas | Cadastro e importação de avaliações, histórico, gráficos e análise corporal |
| Alimentação | Dieta atual, registro de refeições, adesão e importação de Excel ou PDF |
| Treinos | Planos de treino, séries de musculação e cardio, adesão e importação de Excel ou PDF |
| Meu perfil | Nome e contato. Sexo e altura são opcionais para as estimativas |

## Importar avaliações, dietas e treinos

Os importadores aceitam Excel (`.xlsx`) e PDF. Cada tela oferece os dois formatos de modelo. No PDF, preencha os campos editáveis em um leitor de PDF, salve com as alterações e envie o arquivo. O limite é de 5 MB para avaliações e dietas, e 10 MB para treinos. O PDF pode ter até 30 páginas.

Cada arquivo Excel pode ocupar até 20 MB depois da descompactação e conter até 128 partes internas. O limite é de 1.000 linhas de dados por aba, além do cabeçalho, e de 25.000 células no arquivo inteiro. A API solicita o cancelamento de prévias e importações após 15 segundos. Se o arquivo ultrapassar esses limites, remova abas e formatações desnecessárias e use o modelo da aplicação.

Para importar uma tabela a partir de outro PDF com texto selecionável, use os cabeçalhos e a ordem de colunas do Excel. Uma forma de obter esse layout é exportar **somente as abas de dados para um PDF**, sem a aba Instruções. Mantenha cada registro em uma linha, repita os cabeçalhos em cada página e ajuste a impressão para que todas as colunas caibam na largura. Em dieta, inclua as tabelas Dieta e Refeições. Em treino, inclua Treinos e Exercícios.

Revise os dados na prévia do Ritmado antes de confirmar. Para documentos digitalizados, protegidos por senha ou com outro layout, transfira os dados para o modelo em Excel.

## Telas da aplicação

Capturas do ambiente de desenvolvimento com dados fictícios.

| Peso e medidas | Alimentação | Treinos |
| --- | --- | --- |
| [![Resumo de medidas e análise corporal](docs/imagens/peso-e-medidas.png)](docs/imagens/peso-e-medidas.png) | [![Dieta atual e registro de refeições](docs/imagens/alimentacao.png)](docs/imagens/alimentacao.png) | [![Plano de treino com exercícios e registro de séries](docs/imagens/treinos.png)](docs/imagens/treinos.png) |

## Autenticação e banco de dados

O cadastro local exige uma declaração de 18 anos ou mais. Contas existentes e contas com login externo confirmam a maioridade antes de acessar as áreas privadas. A **Visão geral** mostra os primeiros passos depois da confirmação. O e-mail de contato pode ser editado separadamente do endereço de login.

As importações funcionam com uma conta autenticada e com maioridade confirmada. Sexo e altura são opcionais no perfil, e a idade pode ser informada em anos completos na data da avaliação. Sem os dados necessários, o app salva as medidas e deixa a respectiva estimativa indisponível. Os modelos antigos continuam aceitos. Os novos modelos de avaliações incluem a coluna opcional **Idade (anos)**.

Na transição para a v2, a migration adiciona a confirmação de maioridade e preenche a idade das avaliações históricas válidas a partir das datas já armazenadas. Ela não apaga as datas de nascimento antigas. Valide a conversão e o plano de recuperação antes de aplicá-la em produção.

A página inicial e a ficha de exemplo são públicas. As telas pessoais e o importador exigem uma sessão. Use `/register` para criar uma conta e `/login` para entrar com e-mail e senha. A senha deve ter de 12 a 128 caracteres, com maiúscula, minúscula, número e símbolo. O ASP.NET Core Identity armazena o hash da senha e bloqueia o login por 15 minutos depois de cinco tentativas malsucedidas. O identificador do perfil continua associado ao histórico de avaliações, refeições e treinos.

A API usa um cookie de sessão HTTPS, `HttpOnly` e `SameSite=Lax`, com validade de oito horas. O frontend consulta `GET /api/auth/me` ao abrir a aplicação. Para chamar a API diretamente, obtenha um token de `GET /api/auth/csrf` e envie-o no cabeçalho `X-CSRF-Token` junto com o cookie nas operações de alteração, incluindo cadastro, login e logout. Após o login, use o token retornado por `GET /api/auth/me`, que pertence à sessão autenticada.

| Endpoint | Resultado |
| --- | --- |
| `GET /api/auth/csrf` | Retorna o token antifalsificação para a sessão atual |
| `POST /api/auth/register` | Recebe `email` e retorna `202` para endereços válidos quando o envio está disponível, incluindo endereços cadastrados |
| `POST /api/auth/register/complete` | Recebe `token`, `name`, `password` e `adultConfirmed`. Retorna `204` após concluir o cadastro ou quando o endereço já possui uma conta |
| `POST /api/auth/login` | Autentica com `email` e `password`, define o cookie e retorna `204` |
| `GET /api/auth/me` | Retorna `id`, `email`, `nome`, `avatarUrl`, `authenticated`, `googleLinked`, `roles` e `csrfToken`. Para visitantes, retorna `401` |
| `POST /api/auth/logout` | Encerra a sessão. Retorna `204` no login local ou a URL de saída para sessões Auth0 |

As rotas privadas retornam `401` em JSON quando a sessão está ausente ou expirada e `403` quando falta permissão. O frontend redireciona para o login ao receber `401` de uma rota privada.

### Configurar o e-mail de cadastro

O cadastro local envia um link com validade de 30 minutos. O titular confirma o endereço pelo link, escolhe a senha e declara a maioridade. Contas existentes continuam entrando com suas credenciais atuais.

Para entregar mensagens pelo Resend, verifique o domínio do remetente e configure as variáveis abaixo no serviço ASP.NET Core. Em desenvolvimento, use os user-secrets com as chaves correspondentes separadas por dois-pontos. Guarde a chave de API no gerenciador de segredos da hospedagem.

| Variável | Valor |
| --- | --- |
| `Email__ResendApiKey` | Chave do Resend com permissão de envio |
| `Email__From` | Endereço remetente de um domínio verificado no Resend |
| `Email__ConfirmationOrigin` | Origem HTTPS do site, como `https://localhost:61869` para Vite local. Pode ser omitida quando `Frontend__Origin` ou `Hosting__PublicOrigin` já aponta para o site |

A API limita solicitações por IP e envios a cinco por destinatário por hora, por instância. Configure chaves persistentes de Data Protection para preservar os links durante reinicializações. O modo piloto continua com login exclusivo pelo Google. [Documentação do Resend](https://resend.com/docs/api-reference/emails/send-email)

### Configurar e migrar o PostgreSQL

Instale o SDK .NET 10, Node.js 22.12+ ou 24 e PostgreSQL. Configure a conexão local com user-secrets.

```powershell
dotnet dev-certs https --trust
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=fitnessanalytics_dev;Username=SEU_USUARIO;Password=SUA_SENHA" --project FitnessAnalytics.Server
dotnet tool install --global dotnet-ef --version 10.0.16
```

Para um banco vazio, execute as migrations abaixo. Em Development, o comando `dotnet run --project FitnessAnalytics.Server --launch-profile http -- --init-dev-db` também aplica as migrations.

Para um banco criado antes das migrations do EF, confirme que o esquema anterior da aplicação está em `public`. Se a tabela `user_identities` estiver ausente, aplique primeiro o [script de vínculos do Auth0](FitnessAnalytics.Server/Data/Sql/001_user_identities.sql). Em seguida, registre o esquema existente como ponto de partida. Esse passo mantém os dados e permite aplicar somente as migrations pendentes.

```powershell
psql -h localhost -U SEU_USUARIO -d fitnessanalytics_dev -W -v ON_ERROR_STOP=1 -f FitnessAnalytics.Server/Data/Sql/002_baseline_existing.sql
```

Aplique as migrations no banco configurado.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project FitnessAnalytics.Server
```

### Executar localmente

No VS Code, abra a pasta `FitnessAnalytics` com **Arquivo → Abrir Pasta**. Use **Terminal → Novo Terminal** para abrir dois terminais PowerShell. Na primeira configuração do banco, siga a seção anterior para aplicar as migrations.

No primeiro terminal, a partir da raiz do projeto, inicie a API em HTTPS.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project FitnessAnalytics.Server --no-launch-profile --urls https://localhost:7112
```

No segundo terminal, também a partir da raiz, inicie o frontend. Execute `npm.cmd ci` na primeira vez ou após mudanças nas dependências.

```powershell
cd fitnessanalytics.client
npm.cmd ci
npm.cmd run dev
```

Mantenha os dois terminais abertos e acesse o [Ritmado](https://localhost:61869). Se o frontend já estiver rodando, reutilize-o. Use `Ctrl+C` no terminal da API para encerrá-la antes de iniciá-la por outra sessão de depuração. Isso libera o executável de Debug para a próxima compilação.

O Vite encaminha `/api` para a API durante o desenvolvimento. Se servir o frontend e a API em origens HTTPS distintas do mesmo site, informe a origem exata do frontend em `Frontend__Origin` no servidor e a origem da API em `VITE_API_BASE_URL` durante o build do frontend. Em produção, configure `ConnectionStrings__DefaultConnection` no gerenciador de segredos da hospedagem e persista as chaves do ASP.NET Core Data Protection entre reinicializações e réplicas.

Se a senha de conexão que esteve no histórico do Git ainda estiver ativa, troque-a no PostgreSQL e atualize o segredo da API.

### Login com Google

1. No Google Auth Platform, configure **Ritmado** como o nome do app em **Branding**. Em **Audience**, escolha **External** se usuários de fora da sua organização Google Workspace puderem entrar. [Documentação do Console](https://support.google.com/cloud/answer/15544987)
2. Em **Clients**, crie um cliente OAuth do tipo **Web application**. Em **Authorized redirect URIs**, cadastre exatamente `https://localhost:61869/api/auth/google/oauth-response` para o fluxo local com o proxy do Vite. Em produção, use o domínio HTTPS que recebe as requisições da API e o mesmo caminho. [Configuração de clientes OAuth](https://support.google.com/cloud/answer/15549257)
3. Guarde o **Client ID** e o **Client secret** no backend. O fluxo usa os escopos `openid`, `profile` e `email`.

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "SEU_CLIENT_ID" --project FitnessAnalytics.Server
dotnet user-secrets set "Authentication:Google:ClientSecret" "SEU_CLIENT_SECRET" --project FitnessAnalytics.Server
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project FitnessAnalytics.Server
```

Em produção, use `Authentication__Google__ClientId` e `Authentication__Google__ClientSecret`. Atrás de um proxy, preserve o host público e configure o encaminhamento HTTPS de forma que o ASP.NET Core reconheça a origem pública da API. Se usar `VITE_API_BASE_URL` para acessar uma API em outra origem do mesmo site, cadastre a URI do domínio da **API** no Google e configure `Frontend__Origin` para a origem do React.

Depois de reiniciar o backend, abra `https://localhost:61869` e clique em **Entrar com Google**. O Google envia o código a `/api/auth/google/oauth-response`. O middleware troca o código no servidor e encaminha o navegador a `/api/auth/google/callback`, que conclui o login pelo Identity.

O primeiro login com e-mail disponível cria um perfil. Se o e-mail já estiver em uso, entre com a conta Ritmado existente e escolha **Meu perfil → Vincular Google**. O vínculo preserva o histórico e usa o identificador estável da conta Google.

### Acesso opcional pelo Auth0

Perfis vinculados ao Auth0 continuam acessíveis por **Entrar com Auth0** enquanto o provedor estiver configurado. O vínculo usa o emissor e o identificador do usuário no provedor. O cadastro local só cria perfis com e-mails disponíveis. Se um usuário com perfil anterior precisar de um novo vínculo, o administrador deve confirmar a titularidade e registrar o par de emissor e identificador em `public.user_identities`.

Configure o Auth0 como **Regular Web Application** com autenticação **POST** no endpoint de token e verificação de e-mail. Sirva o frontend e `/api` na mesma origem pública do fluxo Auth0. Em desenvolvimento, use `https://localhost:61869/api/auth/callback` como callback e `https://localhost:61869/` como destino de logout. Em produção, use as URLs equivalentes da sua origem pública.

```powershell
dotnet user-secrets set "Auth0:Authority" "https://SEU-TENANT.auth0.com" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientId" "SEU_CLIENT_ID" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientSecret" "SEU_CLIENT_SECRET" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:PublicOrigin" "https://localhost:61869" --project FitnessAnalytics.Server
```

## Publicar um piloto fechado

### Railway

Para revisar a separação das contas do banco, os certificados, a retenção dos logs e o ensaio de recuperação, consulte o [guia de infraestrutura](docs/infraestrutura-railway.md).
1. Crie um projeto com um serviço **Postgres** e um serviço ligado a este repositório. Deixe o PostgreSQL na rede privada do projeto e a raiz do repositório como diretório de build da API. O [Dockerfile](Dockerfile) publica React e ASP.NET Core na mesma imagem Linux, com o runtime .NET `10.0.16` incluído.
2. Gere um domínio público apenas para a aplicação. Cadastre no Google o callback `https://SEU-DOMINIO/api/auth/google/oauth-response`. Se o aplicativo OAuth estiver em modo de teste, adicione os convidados também à lista de usuários de teste do Google. Use as variáveis abaixo no serviço da aplicação e preencha os segredos no painel do Railway.

| Variável | Valor |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};SSL Mode=Require;GSS Encryption Mode=Disable` |
| `Hosting__PublicOrigin` | `https://SEU-DOMINIO` |
| `AllowedHosts` | `SEU-DOMINIO;healthcheck.railway.app` |
| `Authentication__Google__ClientId` | Identificador do cliente OAuth |
| `Authentication__Google__ClientSecret` | Segredo do cliente OAuth |
| `Pilot__Enabled` | `true` |
| `Pilot__AllowedEmails__0` | E-mail de teste convidado. Use índices adicionais para os demais convidados. |

Substitua `Postgres` nas referências se o serviço tiver outro nome. A aplicação escuta a porta `PORT` atribuída pelo Railway. A origem pública configurada faz os redirecionamentos OAuth usarem HTTPS quando o Railway termina o TLS. Se for configurar o IP real para os limites de autenticação, use `Hosting__TrustedProxy` apenas com um proxy conhecido. Sem essa configuração, clientes que chegam pelo mesmo endereço de proxy compartilham o limite.

3. O [railway.json](railway.json) aplica as migrations antes de iniciar a versão e verifica `/healthz` antes de liberar o tráfego. Se usar credenciais distintas, configure `ConnectionStrings__Migrations` para o usuário de migração e mantenha a conexão de execução na variável padrão.
4. Se o plano permitir, adicione um volume à aplicação montado em `/var/lib/fitnessanalytics`. A inicialização prepara o diretório privado de chaves e executa a API com um usuário sem privilégios. Em um teste curto com dados fictícios, é possível iniciar sem esse volume, ciente de que sessões podem expirar após reiniciar ou publicar.
5. Teste o login com um e-mail convidado e outro fora da lista. Valide também a gravação no PostgreSQL, o isolamento entre contas e a restauração de um backup antes de coletar dados reais. Guarde uma cópia do backup fora do Railway antes de acabar o trial. [PostgreSQL no Railway](https://docs.railway.com/databases/postgresql) · [Verificação de disponibilidade no deploy do Railway](https://docs.railway.com/deployments/healthchecks)

### Hospedagem e acesso

1. Use o runtime ASP.NET Core .NET 10 com o patch `10.0.16` ou posterior. Execute `dotnet publish FitnessAnalytics.Server -c Release` para publicar a API junto com o frontend. Inicie o artefato com `ASPNETCORE_ENVIRONMENT=Production` e sirva o React e a API no mesmo domínio HTTPS.
2. Crie um PostgreSQL dedicado em rede privada, com backup automático e conexão protegida conforme a hospedagem. Use um usuário de migração e um usuário de execução com os privilégios que a aplicação precisa. Se a credencial que apareceu no Git ainda for válida, revogue-a e atualize os consumidores autorizados. Guarde a conexão em `ConnectionStrings__DefaultConnection` no gerenciador de segredos. Aplique as migrations ao banco dedicado antes de iniciar a API.
3. Configure `AllowedHosts` com o domínio do piloto. Se o proxy terminar o TLS, restrinja o acesso à porta da API ao proxy, preserve o cabeçalho `Host` e encaminhe o esquema HTTPS e o IP do cliente. Configure `Hosting__TrustedProxy` com o IP do proxy que se conecta à API. Use `Hosting__DataProtectionKeysDirectory` para apontar a um diretório absoluto, persistente e fora da raiz web, com acesso restrito e armazenamento criptografado. Separe as chaves por ambiente.
4. Configure o [login com Google](#login-com-google) para o domínio público. Defina `Pilot__Enabled=true` e `Pilot__AllowedEmails__0`, `Pilot__AllowedEmails__1` e outros índices com os e-mails convidados. Reinicie a API após alterar a lista. O piloto aceita contas Gmail ou Google Workspace verificadas da lista, usa um cookie de sessão próprio e desativa autenticação local e Auth0. Para fechar também a página de apresentação, configure um controle de acesso no proxy ou na hospedagem e mantenha o callback do Google funcional.

A aplicação limita as rotas de início de autenticação a 30 solicitações por minuto por IP e prévias e importações de arquivos a 12 por minuto por conta, por instância. Os limites retornam `429` quando atingidos. Configure monitoramento para `GET /healthz`, que retorna `200` quando consegue conectar ao PostgreSQL e `503` quando a conexão falha. Configure alertas para respostas `5xx` e limite o acesso e a retenção dos logs. Evite registrar corpos de requisições, cookies, senhas ou métricas corporais.

### Validação no ambiente publicado

- Verifique os patches com `dotnet --list-runtimes` e rode `dotnet package list --project FitnessAnalytics.Server --vulnerable --include-transitive`. Use `npm audit --omit=dev` na pasta do frontend.
- Com contas de teste, confirme que um e-mail convidado entra pelo Google e um e-mail de fora da lista fica sem sessão. Confirme que o cadastro local está bloqueado e que duas contas convidadas só acessam os próprios perfis, fotos, avaliações, treinos e refeições. Teste o upload, a importação e a reabertura da sessão após reiniciar a API.
- Restaure um backup em um banco isolado, valide os dados e o acesso com a versão publicada, e registre quanto tempo a recuperação levou. Limpe os dados fictícios antes de convidar participantes.

### Meus dados e acesso profissional

Em **Configurações → Meus dados**, a pessoa pode baixar um relatório em PDF ou um ZIP com os dados estruturados da própria conta ou confirmar a exclusão. A exportação e a exclusão exigem login nos últimos 10 minutos. Se o prazo tiver passado, saia, entre novamente e volte a **Configurações**. A exclusão afeta o banco ativo, incluindo foto, avaliações, planos, sessões e vínculos. Cópias históricas seguem a retenção do ambiente. Registre exclusões e reaplique-as antes de liberar dados restaurados.

Em **Configurações → Acesso profissional**, o profissional gera um código e compartilha com a pessoa que quer convidá-lo. O titular escolhe a área, Alimentação ou Treino, e o destinatário aceita o convite em sua própria conta. O vínculo autoriza prévia e importação daquela área. O titular pode revogar o acesso e consultar quem importou e quando. O código identifica uma conta do Ritmado. A verificação de credenciais profissionais é uma etapa separada.

Novos nomes de exercícios importados ficam associados à conta do titular. Os exercícios do catálogo anterior só aparecem na importação para contas que já os referenciam. A exclusão remove exercícios privados e registros legados usados apenas pela conta excluída.

### Privacidade do piloto

Consulte o [inventário de dados](docs/inventario-dados-privacidade.md), o [rascunho do aviso](docs/aviso-privacidade-piloto.md) e o [procedimento de atendimento e restauração](docs/atendimento-privacidade.md).

Antes de aceitar dados reais, informe aos convidados quem é o responsável e qual é seu canal de contato, a finalidade e a base legal do tratamento, os dados coletados, com quem são compartilhados e os prazos de retenção da conta e dos backups. Revise a classificação das avaliações corporais conforme a finalidade e o contexto. Peça apenas os dados necessários ao teste.

Para um grupo pequeno, receba solicitações de acesso ou exclusão pelo canal informado. Confirme a identidade do solicitante, localize os dados pelo identificador da conta e registre o atendimento com o mínimo de dados pessoais. Entregue cópias por um canal privado ao titular verificado.

Para apagar uma conta do piloto, remova primeiro o convite e reinicie a API para bloquear novas sessões e invalidar as existentes para aquele e-mail. No banco dedicado, use uma transação e o identificador verificado da conta. Exclua as sessões de treino antes de excluir a conta, pois elas têm uma chave estrangeira restritiva. Confirme a exclusão das fotos, dos vínculos de login, das avaliações, dos treinos e das refeições antes de concluir o atendimento. Se um backup anterior à exclusão for restaurado, reaplique as exclusões registradas antes de liberar o ambiente. Valide esse procedimento com uma conta fictícia antes do piloto. [Guia de segurança da ANPD](https://www.gov.br/anpd/pt-br/assuntos/noticias/anpd-publica-guia-de-seguranca-para-agentes-de-tratamento-de-pequeno-porte)

## Verificar o projeto

Os testes de integração cobrem cadastro, login local e federado, vínculo com o Google, logout, bloqueio por tentativas, CORS, CSRF e isolamento de dados. Por padrão, usam um banco em memória e provedores simulados. Para rodar os testes no PostgreSQL, aplique as migrations em um banco de testes dedicado e defina `FITNESS_TEST_POSTGRES` com a conexão desse banco. Os testes gravam contas, uma role e avaliações.

```powershell
dotnet test FitnessAnalytics.Server.Tests
cd fitnessanalytics.client
npm run lint
npm run build
```
