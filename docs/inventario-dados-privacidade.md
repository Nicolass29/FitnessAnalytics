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
- O primeiro piloto com dados reais terá uso individual de treinos, alimentação e avaliações corporais. A avaliação corporal é parte central do produto e deve entrar no piloto após validação da base legal e implementação dos controles. Fotos e acesso profissional permanecem fora da proposta inicial. Aplicar o escopo na interface e na API, incluindo uploads e imagens trazidas pelo login externo, quando aplicável.
- Para esse piloto, orientar que campos livres e arquivos de alimentação e treino não incluam diagnósticos, prescrições, laudos ou dados de outras pessoas. Definir como tratar dados de saúde recebidos apesar da orientação e evitar incluir categorias desnecessárias no fluxo.
- No modo acompanhado, contas distintas se vinculam por convite gerado pelo titular e aceito pelo profissional. O titular pode revogar o acesso e consultar o histórico de importações. A responsabilidade pelo tratamento depende das finalidades e decisões de cada parte.
- O backup pago no Railway foi adiado. A estratégia de recuperação e o teste de restauração continuam pendentes.
- No piloto, o controlador é a pessoa física responsável pela operação do Ritmado, identificada no [aviso](aviso-privacidade-piloto.md). Ele monitora o canal `privacidade.ritmado@gmail.com`, que já foi testado. Avaliar o enquadramento para eventual dispensa de encarregado antes de finalizar o aviso.

## Serviços e decisões pendentes

- **Railway** — hospeda a aplicação e o PostgreSQL. A região `iad` do banco foi observada no ambiente publicado. Confirmar a região da aplicação, as condições contratuais do plano, o mecanismo de transferência aplicável, a retenção efetiva dos logs e a localização de eventuais cópias. [Contrato de tratamento do Railway](https://railway.com/legal/dpa) · [Transferência internacional segundo a ANPD](https://www.gov.br/anpd/pt-br/assuntos/assuntos-internacionais/transferencia-internacional-de-dados)
- **Google** — o Gmail recebe solicitações enviadas ao canal de privacidade. O login Google está disponível no ambiente atual e fornece ao Ritmado identificação básica, perfil e e-mail quando usado. Confirmar se o login Google fará parte do piloto real e revisar os termos aplicáveis a cada uso. Auth0 estava desativado na última verificação do ambiente publicado. [Código do login Google](../FitnessAnalytics.Server/Authentication/FitnessGoogleAuthentication.cs) · [Privacidade do Google](https://policies.google.com/privacy?hl=pt-BR)
- **Resend** — envia o link de confirmação de cadastro e recebe o endereço do destinatário e o conteúdo dessa mensagem. Foi validado no modo de teste. O fornecedor informa que armazena mensagens e logs nos EUA e não assina as cláusulas-padrão da ANPD. Recomenda-se manter o cadastro por e-mail limitado a testes internos enquanto não for validado um mecanismo de transferência aplicável. [Informações do Resend](https://resend.com/security/gdpr/)
- **Dados corporais e público** — revisar quais avaliações e registros podem revelar informações de saúde no contexto do produto e definir a base legal por finalidade. A v2 solicita idade, sexo e altura quando usados na estimativa correspondente.
- **Campos livres** — verificar onde nomes de exercícios, alimentos e observações podem receber informações pessoais. Incluir os exercícios legados do catálogo compartilhado nos testes de acesso e exclusão.
- **Responsável e atendimento** — registrar os pedidos recebidos no canal de privacidade já validado. Definir prazos de retenção para conta, registros, logs e backups. Validar a captura de exclusões para reaplicação após restaurar cópias antigas.

## Implementação na v2

A declaração de maioridade foi separada das estimativas. As importações deixam de exigir dados corporais e a idade é armazenada na avaliação quando informada. A data de nascimento deixou de ser coletada e exposta pela API de perfil. A migration é aditiva e conserva as datas anteriores enquanto a remoção desse dado legado e a recuperação de produção são avaliadas.

## Direitos do titular e acesso profissional na v2

- A exportação autenticada disponibiliza um ZIP da própria conta com perfil, foto enviada, avaliações, alimentação, treino e registros de acesso profissional. Hashes de senha, tokens e códigos de convite ficam fora da cópia.
- A exclusão pede confirmação explícita e login recente. A transação encerra a conta no banco ativo e remove dados associados. Backups seguem a retenção do ambiente. O procedimento de reaplicação de exclusões após restauração continua relevante para produção.
- Vínculos profissionais usam código de conta, convite, aceite e revogação. Os escopos atuais permitem importação de alimentação ou treino. O titular consulta as importações delegadas. A validação de registro profissional e as responsabilidades de tratamento permanecem decisões do produto.

## Bases legais propostas para o primeiro piloto

A proposta parte do uso individual de treinos, alimentação e acompanhamento corporal. O controlador deve aprovar a base de cada finalidade e verificar se os controles correspondentes estão ativos antes de publicar o aviso.

| Finalidade | Dados necessários | Base proposta e condição |
| --- | --- | --- |
| Criar e manter a conta | Identificador ou e-mail de login, nome de exibição, credencial e declaração de maioridade. | Execução do acordo de participação ou procedimentos preliminares a pedido do titular (LGPD, art. 7º, V), quando esses dados forem necessários para prestar o serviço solicitado. Descrever o escopo do piloto no convite ou nos termos de participação. |
| Salvar e importar treinos e refeições | Exercícios, séries, cargas, refeições, alimentos e datas que a pessoa escolhe registrar. | Execução do acordo de participação (art. 7º, V) para dados comuns necessários às funções solicitadas. Na importação, limitar aos campos do modelo e descartar o arquivo bruto ao concluir o processamento, inclusive em falhas. |
| Acompanhar evolução corporal | Peso, medidas, dados necessários aos cálculos escolhidos e indicadores resultantes, associados à conta. | Consentimento específico, destacado e demonstrável (art. 11, I), sujeito à validação do controlador. A implementação exige autorização antes do registro ou prévia de importação e permite revogação em Configurações. |
| Prevenir abuso de login e diagnosticar falhas | Identificador de requisição, IP usado no limite de requisições, horário, rota e tipo de erro, conforme a fonte. | Legítimo interesse (art. 7º, IX e art. 10) para dados comuns, condicionado a documentar finalidade, necessidade, impactos e salvaguardas. Restringir acesso e retenção. Omitir senhas, tokens, conteúdo de arquivos e informações de saúde dos logs. |
| Atender direitos dos usuários | Identificador da conta ou contato, tipo de pedido, datas, checagem de identidade proporcional e resultado. | Cumprimento de obrigação legal ou regulatória (art. 7º, II), na medida necessária para atender as obrigações da LGPD. Registrar somente o necessário ao atendimento e à comprovação. |

Fotos e acesso profissional permanecem fora da proposta inicial. Tratar separadamente usos futuros dos dados corporais, em especial compartilhamento, publicidade ou análise para outra finalidade. Textos ou planilhas de treino e refeições também podem revelar saúde, por exemplo, quando incluem uma dieta prescrita para tratar uma doença. Orientar o uso de fichas e refeições comuns, limitar campos e importações e definir como restringir e eliminar conteúdo recebido fora da finalidade informada, conforme aplicável.

O acompanhamento começa desativado, inclusive para contas anteriores à migração. A conta pode continuar usando treinos e refeições. A versão `corporal-v1` cobre o histórico individual, a evolução, os indicadores corporais e a estimativa de energia exibida em Alimentação. A API fornece o texto exibido na interface. Mudanças de finalidade exigem uma nova versão e nova autorização.

Cada mudança de decisão grava a conta, a versão, a autorização ou revogação e o instante em UTC. O ZIP inclui esse histórico em `consentimento-corporal.json`. A API verifica a permissão nas avaliações, nas prévias e importações, na análise e no perfil. A revogação interrompe esses usos. O titular pode exportar o histórico anterior, pedir a eliminação das medidas pelo canal de privacidade ou excluir a conta. Definir o prazo de conservação após revogação e validar a reaplicação de revogações e exclusões antes de reabrir um banco restaurado.

[LGPD, arts. 7º, 10, 11 e 18](https://www2.camara.leg.br/legin/fed/lei/2018/lei-13709-14-agosto-2018-787077-normaatualizada-pl.html) · [Guia de legítimo interesse da ANPD](https://www.gov.br/anpd/pt-br/centrais-de-conteudo/materiais-educativos-e-publicacoes/guia_orientativo_hipoteses_legais_tratamento_de_dados_pessoais_legitimo_interesse)

## Retenção e exclusão propostas

Os prazos são metas operacionais propostas. Confirmar a configuração real e a possibilidade de cumprimento antes de divulgá-los.

Proposta para encerramento do piloto: avisar os participantes, dar 30 dias para exportação após o encerramento e então remover contas e conteúdo da base ativa, ressalvadas hipóteses de conservação aplicáveis. Pedidos individuais de exclusão podem ser tratados antes. Se houver cópias, a proposta é fazê-las expirar em até 30 dias, após validar o procedimento de restauração e registro de exclusões. Levantar a retenção efetiva dos logs por fonte e definir o prazo de atendimento com base na finalidade e nas obrigações aplicáveis. Esses prazos ainda dependem de aprovação e implementação.

| Tratamento | Retenção e exclusão propostas |
| --- | --- |
| Conta, autenticação e funções solicitadas | Durante a conta ativa. Excluir da base ativa no encerramento, conforme a janela de exportação aprovada e com exceções documentadas por finalidade e obrigação aplicável. |
| Treino, alimentação e avaliações históricas existentes | Excluir no encerramento da conta e tratar pedidos pontuais pelo canal. Revisar e programar a eliminação da data de nascimento legada. |
| Vínculos e importações profissionais, fora do piloto | Revogação encerra novas importações. Proposta futura de até 90 dias para vínculos encerrados e histórico operacional de importações, desde que a auditoria e a configuração suportem o prazo. Dados importados seguem a regra da conta do titular. |
| Arquivos temporários e registros técnicos | Descartar arquivos brutos ao concluir o processamento, incluindo falhas, e verificar temporários da hospedagem. Proposta de até 30 dias para logs operacionais, sujeita às obrigações legais de guarda aplicáveis. |
| Atendimento, comprovação e backups | Proposta de até 30 dias para backups, condicionada à configuração real. Manter o registro mínimo de exclusões até expirar a última cópia que possa conter a conta. Aprovar prazo próprio para protocolos e comprovantes de atendimento. |

Consulte o [procedimento de atendimento e restauração](atendimento-privacidade.md) para a validação com contas fictícias.

## Sequência de trabalho

1. **Transição das contas existentes.** Comparar resultados de avaliações históricas e testar contas sem data de nascimento, aniversários e avaliações retroativas. Planejar a retirada da data de nascimento após validar a conversão, a estratégia de recuperação e a retenção dos backups.
2. **Definições de tratamento.** Validar bases legais, retenção e fornecedores, incluindo os registros que podem revelar dados de saúde. Concluir a avaliação sobre o encarregado antes de publicar o aviso e abrir o piloto para dados reais.
3. **Acesso profissional e restauração.** Testar importações autorizadas, revogação e histórico com contas fictícias. Incluir exercícios legados e os vínculos profissionais no ensaio de recuperação e reaplicação de exclusões.

[LGPD, arts. 6º, 9º, 11, 14, 18 e 37](https://www2.camara.leg.br/legin/fed/lei/2018/lei-13709-14-agosto-2018-787077-normaatualizada-pl.html) · [Guia e checklist da ANPD](https://www.gov.br/anpd/pt-br/assuntos/noticias/anpd-publica-guia-de-seguranca-para-agentes-de-tratamento-de-pequeno-porte)
