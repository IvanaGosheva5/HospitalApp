# 🏥 HospitalApp

Уеб приложение за управление на болница, разработено с **ASP.NET Core MVC** като курсов проект за модул **ASP.NET Advanced** в SoftUni.

Проектът надгражда версията от модул ASP.NET Fundamentals с потребители и роли, административна зона, слой с услуги, търсене и страници, unit тестове и централизирана обработка на грешки.

---

## 📋 Функционалности

### Публична част (без вход)
- Разглеждане на отделенията и лекарите
- Регистрация и вход

### Потребител (роля `User`)
- Всичко от публичната част
- Записване на часове за преглед

### Администратор (роля `Administrator`)
- Пълно управление (CRUD) на отделения, лекари, пациенти и медицински картони
- Търсене и странициране на пациенти и медицински картони
- **Admin Area**: табло със статистика и управление на ролите на потребителите

---

## 🛠️ Технологии

| Технология | Използване |
|---|---|
| ASP.NET Core MVC (.NET 10) | Уеб framework |
| Entity Framework Core 10 | ORM, миграции |
| Microsoft SQL Server (LocalDB) | База данни |
| ASP.NET Core Identity | Потребители, роли, вход |
| Razor Views, Bootstrap 5, Bootstrap Icons | Потребителски интерфейс |
| xUnit + EF Core InMemory | Unit тестове |
| Coverlet + ReportGenerator | Code coverage |

---

## 🏗️ Архитектура

Приложението е разделено на слоеве:


Controllers  →  Services (интерфейси)  →  ApplicationDbContext  →  SQL Server
     ↓
  Views / ViewModels


- **Controllers**: приемат заявката, валидират входа и връщат изглед. Не работят директно с базата.
- **Services**: цялата бизнес логика (търсене, странициране, валидация, правила за изтриване).
- **Dependency Injection**: контролерите зависят от интерфейси (`IPatientService` и др.), регистрирани в `Program.cs`.
- **SOLID**: Single Responsibility (тънки контролери) и Dependency Inversion (зависимост от абстракции).

### Структура на проекта


HospitalApp/
├── Areas/Admin/          # Административна зона (Dashboard, управление на роли)
├── Common/               # Константи за роли, помощни типове (Paging, DeleteResult)
├── Controllers/          # MVC контролери
├── Data/                 # DbContext, ApplicationUser, seed данни
├── Migrations/           # EF Core миграции
├── Models/               # Entity модели
├── Services/             # Бизнес логика (интерфейси + имплементации)
├── ViewModels/           # Модели за изгледите
├── Views/                # Razor изгледи и partial views
└── wwwroot/              # CSS, JS, статични файлове

HospitalApp.Tests/
├── Common/               # Тестове за помощните класове
└── Services/             # Тестове за услугите


---

## 🗄️ База данни

| Entity | Описание | Връзки |
|---|---|---|
| `Department` | Болнично отделение | 1 → много `Doctor` |
| `Doctor` | Лекар | много → 1 `Department` |
| `Appointment` | Записан час | много → 1 `Doctor` |
| `Patient` | Пациент (уникален имейл) | 1 → много `MedicalRecord` |
| `MedicalRecord` | Медицински картон | много → 1 `Patient`, много → 1 `Doctor` |
| `ApplicationUser` | Потребител (разширява `IdentityUser`) | Identity роли |

- Уникален индекс на `Patient.Email` (проверка и на ниво база данни)
- `DeleteBehavior.Restrict`: пациент или лекар с медицински картони не може да бъде изтрит
- Seed данни: отделения, лекари, пациенти, картони, записвания, роли и администратор

---

## 🔐 Сигурност

- **Хеширани пароли** и заключване на профила след 5 грешни опита за вход (ASP.NET Identity)
- **Авторизация по роли** с `[Authorize(Roles = ...)]` на контролерите
- **Защита от CSRF**: `[ValidateAntiForgeryToken]` на всички POST заявки
- **Защита от overposting**: `[Bind]` на всички Create и Edit действия
- **Защита от SQL injection**: само LINQ и EF Core (параметризирани заявки)
- **Защита от XSS**: Razor кодира автоматично целия изход
- **Защита от open redirect**: `Url.IsLocalUrl` при вход
- **Валидация** от страна на клиента (jQuery Validation) и на сървъра (`ModelState` + проверки в услугите)
- **Собствени страници за грешки** 404 и 500, без изтичане на вътрешна информация

---

## 🚀 Стартиране

### Изисквания
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022/2026 с ASP.NET workload
- SQL Server LocalDB (идва с Visual Studio)

### Стъпки

```bash
git clone https://github.com/IvanaGosheva5/HospitalApp.git
cd HospitalApp
```

1. Отворете `HospitalApp.slnx` във Visual Studio.
2. Проверете connection string-а в `HospitalApp/appsettings.json`.
3. Стартирайте с **Ctrl+F5**.

Базата данни се създава автоматично при първото стартиране: миграциите се прилагат и seed данните се добавят.

### Администраторски профил

| Имейл | Парола |
|---|---|
| `admin@hospital.bg` | `Admin123!` |

> Профилът е само за демонстрация. Данните се задават в секцията `AdminUser` в `appsettings.json`.

---

## 🧪 Тестове

Проектът съдържа **47 unit теста** (xUnit), които покриват бизнес логиката. Всеки тест използва отделна InMemory база данни.


dotnet test


### Code coverage


dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html -classfilters:"+HospitalApp.Services.*;+HospitalApp.Common.*"
```

**Line coverage на бизнес логиката (Services + Common): 100%** (изискване: минимум 65%)

![Coverage](docs/screenshots/coverage.png)

---

## 📸 Снимки

### Начална страница
![Home](docs/screenshots/home.png)

### Пациенти: търсене и странициране
![Patients](docs/screenshots/patients.png)

### Медицински картони
![Medical records](docs/screenshots/medical-records.png)

### Admin Area: табло
![Admin dashboard](docs/screenshots/admin-dashboard.png)

### Admin Area: управление на потребители
![Admin users](docs/screenshots/admin-users.png)

---

## 👤 Автор

**Ivana Gosheva** – [GitHub](https://github.com/IvanaGosheva5)

Курсов проект за SoftUni, модул ASP.NET Advanced.