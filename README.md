# SmartMeal

SmartMeal — тестовое задание, демонстрирующее взаимодействие с сервером меню/заказов. Решение включает три основных
компонента: HTTP-библиотеку, gRPC-библиотеку и консольное приложение, использующее PostgreSQL через EF Core.

## Архитектурный подход

В ТЗ уже заложено чёткое разделение слоёв, что близко к многослойной (layered) архитектуре и нет требований, для которых нужна чистая архитектура. Этого достаточно, чтобы соблюсти принципы SRP и тестопригодность, не усложняя структуру лишними слоями.

В задании не было указаны требования к тестированию, но я добавил минимальный набор тестов, чтобы убедиться в
работоспособности, поскольку у нас нет реальной системы, на которой можно было бы проверить.

## Запуск

1. **Настройте PostgreSQL** и пропишите строку подключения в `SmartMeal.Console/appsettings.json` (
   `ConnectionStrings:Default`).
2. **Выберите транспорт (HTTP или gRPC)** в `SmartMeal.Console/appsettings.json`:
   ```json
   "Client": {
     "Transport": "Http" // или "Grpc"
   }
   ```
    - `Http` — используется `SmartMeal.HttpClient` (обмен через HTTP + Basic auth).
    - `Grpc` — используется `SmartMeal.GrpcClient` (обмен через gRPC по proto-контракту).
3. При необходимости скорректируйте адреса серверов в тех же настройках:
    - `Server:Http:BaseUrl` — endpoint HTTP-сервера.
    - `Server:Grpc:Address` — адрес gRPC-сервера.
4. **Выполните миграции и инициализацию БД** (из корня репозитория):
   ```bash
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project SmartMeal.Console/SmartMeal.Console.csproj --startup-project SmartMeal.Console/SmartMeal.Console.csproj
   ```
5. **Соберите solution**:
   ```bash
   dotnet build SmartMeal.sln
   ```
6. **Запустите консольное приложение**:
   ```bash
   dotnet run --project SmartMeal.Console/SmartMeal.Console.csproj
   ```
