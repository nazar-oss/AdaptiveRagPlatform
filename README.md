# AdaptiveRagPlatform

Адаптивна освітня RAG-платформа на базі **.NET 10**, **Blazor**, **DuckDB** та **Cohere AI** (з підтримкою Function Calling та версіонованих промптів `v1`–`v3`).

## Архітектура рішення (`src/`)
- **`AdaptiveRag.Api`** — REST API (Minimal API) для взаємодії з AI-асистентом та перевірки відповідей.
- **`AdaptiveRag.Web`** — користувацький веб-інтерфейс на Blazor.
- **`AdaptiveRag.Ai`** — ядро інтеграції з Cohere (`command-a-03-2025`), RAG-пошук та інструменти Function Calling (`PlatformTools`).
- **`AdaptiveRag.Data`** — шар доступу до даних на Entity Framework Core.
- **`KnowledgeBase.Indexer`** — модуль індексації конспектів (`docs/`) та семантичного пошуку на DuckDB.

## Параметри RAG та індексації
- **Модель генерації / Function Calling:** `command-a-03-2025` (Cohere API)
- **Модель embeddings:** `embed-multilingual-v3.0` (розмірність векторів `1024`, метрика `array_cosine_distance`)
- **Векторна БД:** DuckDB (`FLOAT[1024]`)
- **Оптимальний chunking:** розмір `700` символів, перекриття `100` символів (поділ за межами абзаців та речень)
- **Якість пошуку (eval):** `Hit@3 = 7/7 (100%)`, середня позиція першого релевантного чанка — `1.00`

## Інструкція із запуску

### 1. Налаштування API-ключа Cohere
Ключ не зберігається в репозиторії з міркувань безпеки. Перед запуском задайте змінну середовища у терміналі (PowerShell):
```powershell
$env:COHERE_API_KEY="cohere_BjB4Ah82umJkFbRSgqSg4E4KGwaoWEXyf6DIh9RU4Damvs"
