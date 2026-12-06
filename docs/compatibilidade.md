# Compatibilidade — Winco (semana 4)

Windows 11 25H2, build 26200.9457. Ensaio de 3 de dezembro de 2026.

“Funciona” indica um efeito visível. “Sem efeito” indica que o aspeto se manteve durante a observação. O código `0x00000000` assinala sucesso da chamada quando o efeito visual ficou por confirmar.

| Aplicação | Cantos retos | Borda vermelha | Barra azul | Texto branco | Barra escura | Mica | Opacidade 70% |
|---|---|---|---|---|---|---|---|
| WincoTestTarget | funciona | 0x00000000 | sem efeito | sem efeito | sem efeito | sem efeito | funciona |
| Bloco de Notas | por testar | por testar | por testar | por testar | por testar | por testar | por testar |
| Paint | por testar | por testar | por testar | por testar | por testar | por testar | por testar |
| Explorador de Ficheiros | por testar | por testar | por testar | por testar | por testar | por testar | por testar |
| Chrome | por testar | por testar | por testar | por testar | por testar | por testar | por testar |
| VS Code | por testar | por testar | por testar | por testar | por testar | por testar | por testar |
| Definições | 0x00000000 | 0x00000000 | 0x00000000 | 0x00000000 | 0x00000000 | 0x00000000 | 0x00000000 |
| Gestor de Tarefas | erro 0x80070006 | erro 0x80070006 | erro 0x80070006 | erro 0x80070006 | erro 0x80070006 | erro 0x80070006 | erro 0x80070005 |

- No WincoTestTarget, os sete botões devolveram `0x00000000`. **Repor** também devolveu `0x00000000`, restaurou a opacidade e voltou a arredondar os cantos. A barra já estava escura e o texto já estava branco antes dos testes. O contorno da captura impediu a confirmação da cor da borda.
- Nas Definições, a janela principal `ApplicationFrameWindow` pertence a `ApplicationFrameHost.exe`. A filha `Windows.UI.Core.CoreWindow` pertence a `SystemSettings.exe`.
- No Gestor de Tarefas, foram medidos seis erros de DWM `0x80070006` e um erro de opacidade `0x80070005`, com o Winco iniciado normalmente.
