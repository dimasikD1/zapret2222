ZapretGUI Desktop FIX2

1. Распакуйте проект и соберите через Start-Build.bat.
2. Поместите готовый ZapretGUI.exe рядом с полным пакетом Flowseal либо выберите корневую папку кнопкой «Папка».
3. Не перемещайте BAT-файлы из официального пакета: они используют относительные пути к service.bat, bin, lua и lists.
4. Для запуска требуется Windows и права администратора. Используйте официальный пакет Flowseal.

Приложение ищет BAT-файлы в корне Flowseal и в подпапке strategies.
Перед запуском проверяет service.bat, bin/winws2.exe, WinDivert.dll и WinDivert64.sys.
