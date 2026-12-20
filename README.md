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

## Caçador de drivers multifonte (2.1)

O novo menu **Caçador de drivers** detecta hardware e cruza drivers instalados por WMI, mostra o código de erro, versão, fabricante, assinatura reportada, INF e ID de hardware. É possível filtrar dispositivos com problemas, copiar seu ID e pesquisar no Microsoft Update Catalog, Google, Bing, DuckDuckGo, portais oficiais de fabricantes e ferramentas externas, incluindo Snappy Driver Installer Origin e DriversCloud. O aplicativo sugere uma fonte pelo fabricante e permite abrir três pesquisas de uma vez. As buscas externas são abertas no navegador; o NexBoost não finge rastrear toda a internet ou conhecer versões remotas dos portais sem uma API.

O botão **Buscar no Windows** solicita ao PnPUtil a detecção de alterações de hardware. **Instalar arquivo INF** permite adicionar um pacote de driver previamente baixado e extraído pelo usuário, usando o PnPUtil com UAC, sem relaxar as regras de assinatura e sem forçar o driver. O botão de backup exporta drivers de terceiros para uma pasta escolhida. O Windows Update continua como uma fonte separada. Nenhum instalador externo é executado automaticamente.
