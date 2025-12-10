# SmartMeal

SmartMeal — тестовое задание, демонстрирующее взаимодействие с сервером меню/заказов. Решение включает три основных компонента: HTTP-библиотеку, gRPC-библиотеку и консольное приложение, использующее PostgreSQL через EF Core. Требования описаны в `docs/tech-spec.md` и `docs/ta.md`.

## Архитектурный подход

В ТЗ уже заложено чёткое разделение слоёв, что близко к многослойной (layered) архитектуре и нет требований, для которых нужна чистая архитектура. Этого достаточно, чтобы соблюсти принципы SRP и тестопригодность, не усложняя структуру лишними слоями.

## Запуск

1. Настройте PostgreSQL и пропишите строку подключения в `SmartMeal.Console/appsettings.json` (`ConnectionStrings:Default`).
2. Выполните миграции и инициализацию:
   ```bash
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project SmartMeal.Console/SmartMeal.Console.csproj --startup-project SmartMeal.Console/SmartMeal.Console.csproj
   ```
3. Соберите solution:
   ```bash
   dotnet build SmartMeal.sln
   ```
4. Запустите консольное приложение:
   ```bash
   dotnet run --project SmartMeal.Console/SmartMeal.Console.csproj
   ```

## Дополнительно

- Конфигурация HTTP/gRPC серверов и строки подключения описаны в `appsettings.json`.
- Proto-файл для gRPC расположен в `SmartMeal.GrpcClient/Protos/sms_test.proto`.
- Миграции EF Core находятся в `SmartMeal.Console/Migrations`.
