# NexBoost 2.0 — Central de desempenho Windows

Aplicativo portátil para Windows 10/11 x64, com interface WinForms em português.

## Funcionalidades

- Painel lateral permanente: Visão geral, Drivers, Ferramentas, Diagnóstico e Relatórios.
- Indicador circular de progresso baseado nas etapas reais de análise; 100% significa que as etapas terminaram, não que o PC está 100% saudável.
- Monitoramento de CPU e RAM com gráficos, identificação da GPU e das unidades de armazenamento.
- Diagnóstico de códigos PnP, armazenamento e eventos de desligamento; relatório exportável.
- Busca de drivers pelo Windows Update. O usuário pode selecionar ofertas e confirmar a instalação, que exige permissões de administrador. A instalação pode exigir reinício manual.
- Mais de 40 ferramentas e atalhos pesquisáveis. Não desativa Defender, Firewall, Windows Update ou serviços essenciais.

## Baixar o executável

1. Abra **Actions** no GitHub.
2. Selecione **Build NEXBOOST portable EXE** e a execução mais recente concluída com sucesso.
3. Baixe o artefato **NexBoost-Windows-x64**, extraia o ZIP e execute `NexBoost.exe`.

O build é autossuficiente: não é necessário instalar o .NET no PC de destino.

## Limitações importantes

Os códigos de dispositivos não provam que a causa é um driver. O Windows Update oferece somente as atualizações disponíveis para a configuração e políticas atuais; nenhum pacote de site externo é instalado. Um resultado parcial é informado explicitamente. O estado WMI do disco não é saúde SMART. SFC/DISM estão na aba Ferramentas. O boost seguro limpa temporários antigos e, sob confirmação separada, cache DNS; não promete ganho de FPS.
