# Inventário inicial de dados do Ritmado

Inventário técnico do piloto revisado na `v2`. As finalidades descrevem o uso do produto. As bases legais e os prazos abaixo são propostas para decisão do controlador antes de publicar o aviso.

## Dados tratados pela aplicação

| Categoria | Dados e uso observado | Onde ficam |
| --- | --- | --- |
| Conta e autenticação | Nome, e-mail de login, e-mail de contato, identificadores de conta e estado de cadastro. O ASP.NET Core Identity mantém o hash da senha para contas locais e os vínculos de login externo. | PostgreSQL e cookies de sessão e proteção contra CSRF no navegador. |
| Perfil e foto | Declaração de maioridade, sexo, altura e objetivo alimentam a elegibilidade, o perfil e as estimativas. A data de nascimento é um dado legado de contas antigas. A foto enviada é regravada a partir dos pixels e o login externo pode fornecer uma URL de avatar. | PostgreSQL. A foto enviada pelo usuário é servida por uma rota autenticada. |
| Avaliações corporais | Data, peso, circunferências e indicadores medidos ou estimados, como percentual de gordura, massa magra e metabolismo basal. | PostgreSQL. O app usa os dados para exibir indicadores e evolução. |
| Alimentação | Metas, nomes e horários das refeições, descrições livres de alimentos e histórico de conclusão. | PostgreSQL. Dietas substituídas podem ficar arquivadas. |
| Treino | Fichas, nomes livres de exercícios, sessões, cargas, repetições, duração, distância e outros registros de execução. | PostgreSQL. Exercícios novos importados são vinculados à conta. Entradas de catálogo compartilhadas podem existir em bases antigas. |
| Arquivos de importação | Planilhas e PDFs são recebidos pela API para prévia e importação. Os fluxos revisados persistem os registros extraídos. Verificar o armazenamento temporário da hospedagem e a presença de dados pessoais nos campos livres. | API e infraestrutura de processamento. Dados importados no PostgreSQL. |
| Preferências e operação | Tema e quantidade de refeições sugeridas no navegador. Logs, endereço IP usado nos limites de requisição e backups dependem da operação do serviço. | Preferências em `localStorage`. Logs e backups dependem da configuração de hospedagem. |
| Acesso profissional | Código de conta, identificadores das partes, área autorizada, datas de convite, aceite e revogação e histórico de importações. Permitem vincular contas, limitar a atuação e informar ao titular quem importou e quando. | PostgreSQL. O profissional vinculado pode preparar e importar dados de alimentação ou treino no escopo autorizado. |
| Atendimento ao titular | Número do pedido, tipo de solicitação, identificador da conta, datas e desfecho. O registro de exclusões também permite reaplicar exclusões em uma restauração. | Canal de privacidade e registros operacionais com acesso restrito. Implantação pendente. |

Referências no código. [Modelos](../FitnessAnalytics.Server/Models/Models.cs) · [Mapeamento EF Core](../FitnessAnalytics.Server/Data/ApiContext.cs) · [Fotos](../FitnessAnalytics.Server/Service/ProfilePhotoService.cs) · [Importação de treinos](../FitnessAnalytics.Server/Service/WorkoutImportService.cs)

## Railway em 15/12/2026

A API de produção reportou deploy bem-sucedido da `teste_layoutPM` no commit `6285b34`. A aplicação e o PostgreSQL reportaram o identificador de região `iad`. O PostgreSQL tem volume persistente. A API do Railway retornou zero backups de volume e nenhum agendamento nativo para esse volume. Verificar se existem cópias externas e definir a estratégia de backup antes de testar a restauração. A localização das cópias futuras e o mecanismo aplicável a eventual transferência internacional continuam pendentes.

[Backups do Railway](https://docs.railway.com/volumes/backups) · [Transferência internacional de dados](https://www.gov.br/anpd/pt-br/assuntos/assuntos-internacionais/transferencia-internacional-de-dados)

## Decisões de produto

- O piloto é restrito a pessoas com 18 anos ou mais por autodeclaração de elegibilidade.
- No modo acompanhado, contas distintas se vinculam por convite gerado pelo titular e aceito pelo profissional. O titular pode revogar o acesso e consultar o histórico de importações. A responsabilidade pelo tratamento depende das finalidades e decisões de cada parte.
- O backup pago no Railway foi adiado. A estratégia de recuperação e o teste de restauração continuam pendentes.
- Para o piloto, a proposta é que a pessoa responsável pela operação do Ritmado monitore uma caixa dedicada no domínio do produto. Confirmar a identidade do controlador, o endereço ativo e o enquadramento para eventual dispensa de encarregado. O [rascunho do aviso](aviso-privacidade-piloto.md) fica pendente até essas definições.

## Serviços e decisões pendentes

- **Railway** — confirmar a região do PostgreSQL e dos backups, quem tem acesso, exposição de rede, retenção de logs e backups e evidência de uma restauração isolada. Registrar as condições aplicáveis à hospedagem e à eventual transferência internacional.
- **Google e Auth0** — o código permite login com Google e integração opcional com Auth0. Confirmar quais provedores estarão ativos no piloto, quais dados recebem e em quais condições. O Google solicita identificação básica, perfil e e-mail. [Google](../FitnessAnalytics.Server/Authentication/FitnessGoogleAuthentication.cs) · [Auth0](../FitnessAnalytics.Server/Authentication/FitnessAuthentication.cs)
- **Dados corporais e público** — revisar quais avaliações e registros podem revelar informações de saúde no contexto do produto e definir a base legal por finalidade. A v2 solicita idade, sexo e altura quando usados na estimativa correspondente.
- **Campos livres** — verificar onde nomes de exercícios, alimentos e observações podem receber informações pessoais. Incluir os exercícios legados do catálogo compartilhado nos testes de acesso e exclusão.
- **Responsável e atendimento** — identificar o controlador e o canal de privacidade. Definir prazos de retenção para conta, registros, logs e backups. Testar acesso, correção e exclusão com uma conta fictícia, incluindo o que acontece após restaurar backups antigos.

## Implementação na v2

A declaração de maioridade foi separada das estimativas. As importações deixam de exigir dados corporais e a idade é armazenada na avaliação quando informada. A data de nascimento deixou de ser coletada e exposta pela API de perfil. A migration é aditiva e conserva as datas anteriores enquanto a remoção desse dado legado e a recuperação de produção são avaliadas.

## Direitos do titular e acesso profissional na v2

- A exportação autenticada disponibiliza um ZIP da própria conta com perfil, foto enviada, avaliações, alimentação, treino e registros de acesso profissional. Hashes de senha, tokens e códigos de convite ficam fora da cópia.
- A exclusão pede confirmação explícita e login recente. A transação encerra a conta no banco ativo e remove dados associados. Backups seguem a retenção do ambiente. O procedimento de reaplicação de exclusões após restauração continua relevante para produção.
- Vínculos profissionais usam código de conta, convite, aceite e revogação. Os escopos atuais permitem importação de alimentação ou treino. O titular consulta as importações delegadas. A validação de registro profissional e as responsabilidades de tratamento permanecem decisões do produto.

## Bases legais e retenção propostas

Os prazos são metas operacionais propostas. Confirmar a configuração real e a possibilidade de cumprimento antes de divulgá-los.

| Tratamento | Base legal a validar | Retenção e exclusão propostas |
| --- | --- | --- |
| Conta, autenticação e funções solicitadas | Execução de contrato ou procedimentos preliminares a pedido do titular, para dados comuns necessários ao serviço (art. 7º, V). | Durante a conta ativa. Excluir da base ativa no encerramento, com exceções documentadas por finalidade e obrigação aplicável. |
| Avaliações corporais, alimentação e treino | Classificar por finalidade. Quando revelarem dados de saúde, avaliar base do art. 11. Se escolhido o consentimento, ele deve ser específico, destacado e demonstrável, com mecanismo para revogação. | Durante o uso da função. Excluir no encerramento da conta e tratar pedidos pontuais pelo canal. Revisar e programar a eliminação da data de nascimento legada. |
| Vínculos e importações profissionais | Avaliar o art. 7º, V para dados comuns necessários à função solicitada. Para importações com dados sensíveis, definir a hipótese do art. 11 e a responsabilidade de cada parte. Registrar a autorização de acesso por escopo separadamente da base legal. | Revogação encerra novas importações. Proposta de até 90 dias para vínculos encerrados e histórico operacional de importações, desde que a auditoria e a configuração suportem o prazo. Dados importados seguem a regra da conta do titular. |
| Arquivos temporários e registros técnicos | Aplicar aos arquivos a base definida para o conteúdo processado. Avaliar interesse legítimo para logs com dados comuns estritamente necessários à segurança, mediante avaliação documentada (art. 7º, IX e art. 10). | Descartar arquivos brutos ao concluir o processamento, incluindo falhas, e verificar temporários da hospedagem. Proposta de até 30 dias para logs operacionais, sujeita às obrigações legais de guarda aplicáveis. |
| Atendimento, comprovação e backups | Avaliar cumprimento de obrigação legal ou regulatória para atendimento obrigatório e exercício regular de direitos quando aplicável. Cópias de segurança seguem as finalidades e bases dos dados copiados. | Proposta de até 30 dias para backups, condicionada à configuração real. Manter o registro mínimo de exclusões até expirar a última cópia que possa conter a conta. Aprovar prazo próprio para protocolos e comprovantes de atendimento. |

Consulte o [procedimento de atendimento e restauração](atendimento-privacidade.md) para a validação com contas fictícias.

## Sequência de trabalho

1. **Transição das contas existentes.** Comparar resultados de avaliações históricas e testar contas sem data de nascimento, aniversários e avaliações retroativas. Planejar a retirada da data de nascimento após validar a conversão, a estratégia de recuperação e a retenção dos backups.
2. **Definições de tratamento.** Validar bases legais, retenção e fornecedores, incluindo os registros que podem revelar dados de saúde. Confirmar o controlador e ativar o canal antes de publicar o aviso e abrir o piloto para dados reais.
3. **Acesso profissional e restauração.** Testar importações autorizadas, revogação e histórico com contas fictícias. Incluir exercícios legados e os vínculos profissionais no ensaio de recuperação e reaplicação de exclusões.

[LGPD, arts. 6º, 9º, 11, 14, 18 e 37](https://www2.camara.leg.br/legin/fed/lei/2018/lei-13709-14-agosto-2018-787077-normaatualizada-pl.html) · [Guia e checklist da ANPD](https://www.gov.br/anpd/pt-br/assuntos/noticias/anpd-publica-guia-de-seguranca-para-agentes-de-tratamento-de-pequeno-porte)
