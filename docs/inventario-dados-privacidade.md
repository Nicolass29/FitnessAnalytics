# Inventário inicial de dados do Ritmado

Revisão técnica de 15/12/2026 na branch `teste_layoutPM`, a partir do commit `6285b34`. Use este documento para decidir quais dados o produto precisa e preparar o aviso de privacidade do piloto.

## Dados tratados pela aplicação

| Categoria | Dados e uso observado | Onde ficam |
| --- | --- | --- |
| Conta e autenticação | Nome, e-mail de login, e-mail de contato, identificadores de conta e estado de cadastro. O ASP.NET Core Identity mantém o hash da senha para contas locais e os vínculos de login externo. | PostgreSQL e cookies de sessão e proteção contra CSRF no navegador. |
| Perfil e foto | Data de nascimento, sexo, altura e objetivo alimentam o perfil, as estimativas e as sugestões. A foto enviada é regravada somente com os pixels antes do armazenamento. O login externo pode fornecer uma URL de avatar. | PostgreSQL. A foto enviada pelo usuário é servida por uma rota autenticada. |
| Avaliações corporais | Data, peso, circunferências e indicadores medidos ou estimados, como percentual de gordura, massa magra e metabolismo basal. | PostgreSQL. O app usa os dados para exibir indicadores e evolução. |
| Alimentação | Metas, nomes e horários das refeições, descrições livres de alimentos e histórico de conclusão. | PostgreSQL. Dietas substituídas podem ficar arquivadas. |
| Treino | Fichas, nomes livres de exercícios, sessões, cargas, repetições, duração, distância e outros registros de execução. | PostgreSQL. Nomes novos de exercícios importados também entram no catálogo compartilhado. |
| Arquivos de importação | Planilhas e PDFs são recebidos pela API para prévia e importação. Os fluxos revisados persistem os registros extraídos. Verificar o armazenamento temporário da hospedagem e a presença de dados pessoais nos campos livres. | API e infraestrutura de processamento. Dados importados no PostgreSQL. |
| Preferências e operação | Tema e quantidade de refeições sugeridas no navegador. Logs, endereço IP usado nos limites de requisição e backups dependem da operação do serviço. | Preferências em `localStorage`. Logs e backups dependem da configuração de hospedagem. |

Referências no código. [Modelos](../FitnessAnalytics.Server/Models/Models.cs) · [Mapeamento EF Core](../FitnessAnalytics.Server/Data/ApiContext.cs) · [Fotos](../FitnessAnalytics.Server/Service/ProfilePhotoService.cs) · [Importação de treinos](../FitnessAnalytics.Server/Service/WorkoutImportService.cs)

## Railway em 15/12/2026

A API de produção reportou deploy bem-sucedido da `teste_layoutPM` no commit `6285b34`. A aplicação e o PostgreSQL reportaram o identificador de região `iad`. O PostgreSQL tem volume persistente. A API do Railway retornou zero backups de volume e nenhum agendamento nativo para esse volume. Verificar se existem cópias externas e definir a estratégia de backup antes de testar a restauração. A localização das cópias futuras e o mecanismo aplicável a eventual transferência internacional continuam pendentes.

[Backups do Railway](https://docs.railway.com/volumes/backups) · [Transferência internacional de dados](https://www.gov.br/anpd/pt-br/assuntos/assuntos-internacionais/transferencia-internacional-de-dados)

## Decisões de produto

- O piloto será restrito a pessoas com 18 anos ou mais. Definir como registrar a elegibilidade com o mínimo de dados. O código atual aceita datas de nascimento válidas sem aplicar uma idade mínima no cadastro.
- O produto terá dois modos previstos. No modo pessoal, o titular gerencia seus dados. No modo acompanhado, um nutricionista ou treinador poderá registrar dados no perfil da pessoa. Usar contas distintas, vínculo por convite aceito pelo titular, acesso restrito às pessoas vinculadas, possibilidade de revogação e histórico das alterações. Definir as responsabilidades de cada parte conforme as finalidades e as decisões efetivas.
- O backup pago no Railway foi adiado. A estratégia de recuperação e o teste de restauração continuam pendentes.
- A exigência atual de nascimento, sexo e altura para importar arquivos vem da regra do produto. Proposta para validação: pedir esses dados quando a estimativa escolhida realmente os utilizar e permitir registro manual e importações que não dependam deles. Para restringir o piloto a adultos, avaliar se uma declaração de elegibilidade atende ao fluxo.
- A definição do canal de privacidade ficou para uma etapa posterior. Para o lançamento, definir o responsável pelo atendimento e o endereço ou formulário, assim como a identidade de quem efetivamente decide sobre o tratamento no Ritmado.

## Serviços e decisões pendentes

- **Railway** — confirmar a região do PostgreSQL e dos backups, quem tem acesso, exposição de rede, retenção de logs e backups e evidência de uma restauração isolada. Registrar as condições aplicáveis à hospedagem e à eventual transferência internacional.
- **Google e Auth0** — o código permite login com Google e integração opcional com Auth0. Confirmar quais provedores estarão ativos no piloto, quais dados recebem e em quais condições. O Google solicita identificação básica, perfil e e-mail. [Google](../FitnessAnalytics.Server/Authentication/FitnessGoogleAuthentication.cs) · [Auth0](../FitnessAnalytics.Server/Authentication/FitnessAuthentication.cs)
- **Dados corporais e público** — definir como aplicar o recorte de 18 anos. Revisar quais avaliações e registros podem revelar informações de saúde no contexto do produto e definir a base legal por finalidade. Reavaliar a necessidade de exigir data de nascimento, sexo e altura para importar treinos ou dietas, separando essa exigência dos dados necessários às estimativas corporais.
- **Campos livres** — verificar onde nomes de exercícios, alimentos e observações podem receber informações pessoais. Priorizar o catálogo compartilhado de exercícios e incluir esse caminho nos testes de acesso e exclusão.
- **Responsável e atendimento** — identificar o controlador e o canal de privacidade. Definir prazos de retenção para conta, registros, logs e backups. Testar acesso, correção e exclusão com uma conta fictícia, incluindo o que acontece após restaurar backups antigos.

## Implementação na v2

A declaração de maioridade foi separada das estimativas. As importações deixam de exigir dados corporais e a idade é armazenada na avaliação quando informada. A data de nascimento deixou de ser coletada e exposta pela API de perfil. A migration é aditiva e conserva as datas anteriores enquanto a remoção desse dado legado e a recuperação de produção são avaliadas.

## Direitos do titular e acesso profissional na v2

- A exportação autenticada disponibiliza um ZIP da própria conta com perfil, foto enviada, avaliações, alimentação, treino e registros de acesso profissional. Hashes de senha, tokens e códigos de convite ficam fora da cópia.
- A exclusão pede confirmação explícita e login recente. A transação encerra a conta no banco ativo e remove dados associados. Backups seguem a retenção do ambiente. O procedimento de reaplicação de exclusões após restauração continua relevante para produção.
- Vínculos profissionais usam código de conta, convite, aceite e revogação. Os escopos atuais permitem importação de alimentação ou treino. O titular consulta as importações delegadas. A validação de registro profissional e as responsabilidades de tratamento permanecem decisões do produto.

## Sequência de trabalho

1. **Coleta mínima e piloto 18+.** Proposta: declaração de maioridade para o cadastro local e o primeiro acesso por provedor externo. Retirar data de nascimento, sexo e altura como condição para importar treino, dieta ou avaliações com dados já informados. Pedir idade em anos, sexo e altura quando a estimativa escolhida precisar deles. Guardar a idade efetivamente usada na data da avaliação. Quando faltar um dado, permitir salvar e sinalizar quais estimativas estão indisponíveis.
2. **Transição das contas existentes.** Testar uma migration aditiva em PostgreSQL isolado. Usar a data de nascimento existente para calcular a idade correspondente à data de cada avaliação histórica, quando possível. Comparar os resultados de avaliações existentes e testar contas sem data de nascimento, aniversários e avaliações retroativas. Planejar a retirada da data de nascimento após validar a conversão, a estratégia de recuperação e a retenção dos backups. A primeira etapa pode ser testada com dados fictícios enquanto a recuperação de produção estiver pendente.
3. **Definições de tratamento.** Registrar finalidade, campos necessários, base legal, retenção e fornecedores. Determinar quais registros podem revelar dados de saúde e validar a base legal aplicável a essas finalidades. Confirmar quem responde pelo tratamento e concluir o aviso e o atendimento aos titulares antes de abrir o piloto para dados reais.
4. **Acesso profissional.** Testar o vínculo por convite e aceite, permissões por usuário e por finalidade, revogação imediata e histórico de alterações com contas fictícias. Revisar os nomes livres de exercícios que hoje entram no catálogo compartilhado e incluir o catálogo nos testes de acesso e exclusão.

[LGPD, arts. 6º, 9º, 11, 14, 18 e 37](https://www2.camara.leg.br/legin/fed/lei/2018/lei-13709-14-agosto-2018-787077-normaatualizada-pl.html) · [Guia e checklist da ANPD](https://www.gov.br/anpd/pt-br/assuntos/noticias/anpd-publica-guia-de-seguranca-para-agentes-de-tratamento-de-pequeno-porte)
