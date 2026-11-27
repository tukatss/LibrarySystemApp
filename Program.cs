
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace LibrarySystem
{
    // ==========================================
    // ЛАБОРАТОРНАЯ 7. СЕРИАЛИЗАЦИЯ
    // ==========================================

    public interface ICollectionSerializer<T>
    {
        string FormatName { get; }
        string Serialize(IEnumerable<T> items);
        List<T> Deserialize(string data);
    }

    public class BookDto
    {
        public string Title { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public int AuthorBirthYear { get; set; }
        public string GenreType { get; set; } = "";
        public string GenreName { get; set; } = "";
        public string GenreDescription { get; set; } = "";
        public string GenreExtra { get; set; } = "";
        public int Year { get; set; }
        public string ISBN { get; set; } = "";

        public BookDto() { }
    }

    public static class BookMapper
    {
        public static BookDto ToDto(Book b)
        {
            var dto = new BookDto
            {
                Title = b.Title,
                AuthorName = b.BookAuthor.FullName,
                AuthorBirthYear = b.BookAuthor.BirthYear,
                GenreName = b.BookGenre.Name,
                GenreDescription = b.BookGenre.Description,
                Year = b.Year,
                ISBN = b.ISBN
            };

            switch (b.BookGenre)
            {
                case FictionGenre f:
                    dto.GenreType = "Fiction";
                    dto.GenreExtra = f.IsAgeRestricted.ToString();
                    break;

                case NonFictionGenre n:
                    dto.GenreType = "NonFiction";
                    dto.GenreExtra = n.AcademicField;
                    break;

                case PoetryGenre p:
                    dto.GenreType = "Poetry";
                    dto.GenreExtra = p.RhymeStyle;
                    break;

                default:
                    throw new LibraryException(
                        $"Неизвестный тип жанра: {b.BookGenre.GetType().Name}",
                        "LIB-202"
                    );
            }

            return dto;
        }

        public static Book FromDto(BookDto d)
        {
            Genre genre = d.GenreType switch
            {
                "Fiction" => new FictionGenre(
                    d.GenreName,
                    d.GenreDescription,
                    bool.Parse(d.GenreExtra)
                ),

                "NonFiction" => new NonFictionGenre(
                    d.GenreName,
                    d.GenreDescription,
                    d.GenreExtra
                ),

                "Poetry" => new PoetryGenre(
                    d.GenreName,
                    d.GenreDescription,
                    d.GenreExtra
                ),

                _ => throw new LibraryException(
                    $"Неизвестный тип жанра: {d.GenreType}",
                    "LIB-203"
                )
            };

            return new Book(
                d.Title,
                new Author(d.AuthorName, d.AuthorBirthYear),
                genre,
                d.Year,
                d.ISBN
            );
        }
    }

    public class XmlBookSerializer : ICollectionSerializer<Book>
    {
        public string FormatName => "XML";

        public string Serialize(IEnumerable<Book> items)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            var dtos = items.Select(BookMapper.ToDto).ToList();
            var serializer = new XmlSerializer(typeof(List<BookDto>));

            using (var writer = new StringWriter())
            {
                serializer.Serialize(writer, dtos);
                return writer.ToString();
            }
        }

        public List<Book> Deserialize(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                throw new LibraryException(
                    "Нет данных для десериализации XML.",
                    "LIB-201"
                );

            try
            {
                var serializer = new XmlSerializer(typeof(List<BookDto>));

                using (var reader = new StringReader(data))
                {
                    var dtos = (List<BookDto>)serializer.Deserialize(reader);
                    return dtos.Select(BookMapper.FromDto).ToList();
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new LibraryException(
                    "Некорректный XML-документ.",
                    "LIB-201",
                    ex
                );
            }
        }
    }

    public class JsonBookSerializer : ICollectionSerializer<Book>
    {
        public string FormatName => "JSON";

        public string Serialize(IEnumerable<Book> items)
        {
            throw new NotImplementedException(
                "Сериализация в JSON пока не реализована."
            );
        }

        public List<Book> Deserialize(string data)
        {
            throw new NotImplementedException(
                "Десериализация из JSON пока не реализована."
            );
        }
    }

    // ==========================================
    // ЛАБОРАТОРНЫЕ 1–2. ИНТЕРФЕЙСЫ И ВАРИАНТНОСТЬ
    // ==========================================

    public interface IPrintable
    {
        void PrintDetails();
    }

    public interface IReadOnlyStorage<out T>
    {
        T GetAt(int index);
        int Count { get; }
    }

    public interface IStorageProcessor<in T>
    {
        void Process(T item);
    }

    public class BasePrintProcessor : IStorageProcessor<IPrintable>
    {
        public void Process(IPrintable item)
        {
            item.PrintDetails();
        }
    }

    // ==========================================
    // ЛАБОРАТОРНАЯ 4. ЛОГИРОВАНИЕ
    // ==========================================

    public class LogEventArgs : EventArgs
    {
        public string Message { get; }
        public DateTime Timestamp { get; }

        public LogEventArgs(string message)
        {
            Message = message;
            Timestamp = DateTime.Now;
        }
    }

    public interface ILogTarget
    {
        void WriteLog(object sender, LogEventArgs e);
    }

    public class ConsoleLogTarget : ILogTarget
    {
        private readonly object _lock = new object();

        public void WriteLog(object sender, LogEventArgs e)
        {
            lock (_lock)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine(
                    $"[LOG КОНСОЛЬ] [{e.Timestamp:HH:mm:ss}] {e.Message}"
                );
                Console.ResetColor();
            }
        }
    }

    public class FileLogTarget : ILogTarget
    {
        private readonly object _lock = new object();
        private readonly string _filePath;

        public FileLogTarget(string filePath = "library_log.txt")
        {
            _filePath = filePath;
        }

        public void WriteLog(object sender, LogEventArgs e)
        {
            lock (_lock)
            {
                try
                {
                    string logLine =
                        $"[LOG ФАЙЛ] [{e.Timestamp:yyyy-MM-dd HH:mm:ss}] {e.Message}";

                    File.AppendAllText(
                        _filePath,
                        logLine + Environment.NewLine
                    );
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(
                        $"Ошибка записи в лог-файл: {ex.Message}"
                    );
                }
            }
        }
    }

    public class Logger
    {
        public event EventHandler<LogEventArgs> LogEvent;

        public void Log<T>(T data)
        {
            string message = data?.ToString() ?? "null";
            LogEvent?.Invoke(this, new LogEventArgs(message));
        }
    }

    // ==========================================
    // ЛАБОРАТОРНАЯ 5. ИСКЛЮЧЕНИЯ И КОНФИГУРАЦИЯ
    // ==========================================

    public class LibraryException : Exception
    {
        public string ErrorCode { get; }

        public LibraryException(
            string message,
            string errorCode = "LIB-000",
            Exception inner = null
        ) : base(message, inner)
        {
            ErrorCode = errorCode;
        }

        public void Report(Logger logger)
        {
            logger.Log(
                $"[ОШИБКА БИБЛИОТЕКИ {ErrorCode}] {Message}"
            );
        }
    }

    public class LibraryConfig
    {
        public string LibraryName { get; set; } = "Библиотека";
        public string LogFilePath { get; set; } = "library_activity.log";
        public int MaxBooksPerHall { get; set; } = 10;
        public string ExportFilePath { get; set; } = "catalog_export.xml";

        public static LibraryConfig Load(string path)
        {
            string json = File.ReadAllText(path);

            var config = JsonSerializer.Deserialize<LibraryConfig>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            );

            if (config == null)
                throw new LibraryException(
                    "Файл конфигурации пуст.",
                    "LIB-001"
                );

            if (config.MaxBooksPerHall <= 0)
                throw new LibraryException(
                    "Количество книг в зале должно быть больше нуля.",
                    "LIB-002"
                );

            if (string.IsNullOrWhiteSpace(config.LibraryName))
                throw new LibraryException(
                    "Название библиотеки не может быть пустым.",
                    "LIB-003"
                );

            if (string.IsNullOrWhiteSpace(config.LogFilePath) ||
                string.IsNullOrWhiteSpace(config.ExportFilePath))
                throw new LibraryException(
                    "Пути к файлам не могут быть пустыми.",
                    "LIB-004"
                );

            return config;
        }
    }

    // ==========================================
    // ЛАБОРАТОРНАЯ 6. ОТДЕЛЬНЫЙ ПОТОК ЛОГИРОВАНИЯ
    // ==========================================

    public class SortLogWorker : IDisposable
    {
        private readonly BlockingCollection<string> _queue =
            new BlockingCollection<string>();

        private readonly Logger _logger;
        private readonly Thread _thread;

        public SortLogWorker(Logger logger)
        {
            _logger = logger;

            _thread = new Thread(Run)
            {
                IsBackground = true,
                Name = "SortLogThread"
            };

            _thread.Start();
        }

        public void Post(string message)
        {
            _queue.Add(message);
        }

        private void Run()
        {
            _logger.Log(
                $"Поток логирования сортировки запущен " +
                $"(поток {Environment.CurrentManagedThreadId})."
            );

            foreach (var message in _queue.GetConsumingEnumerable())
            {
                _logger.Log($"[СОРТИРОВКА] {message}");
            }

            _logger.Log("Поток логирования сортировки завершен.");
        }

        public void Stop()
        {
            if (!_queue.IsAddingCompleted)
            {
                _queue.CompleteAdding();
                _thread.Join();
            }
        }

        public void Dispose()
        {
            Stop();
            _queue.Dispose();
        }
    }

    // ==========================================
    // ОБОБЩЕННАЯ КОЛЛЕКЦИЯ
    // ==========================================

    public class LibraryStorage<T> :
        IEnumerable<T>, IReadOnlyStorage<T>
        where T : IPrintable
    {
        private readonly List<T> _items = new List<T>();

        public int Count => _items.Count;

        public void Add(T item)
        {
            if (item == null)
                throw new ArgumentNullException(
                    nameof(item),
                    "Элемент не может быть null!"
                );

            _items.Add(item);
        }

        public T GetAt(int index)
        {
            if (index < 0 || index >= _items.Count)
                throw new IndexOutOfRangeException(
                    "Индекс вне диапазона хранилища!"
                );

            return _items[index];
        }

        public void Sort(Comparison<T> comparer)
        {
            if (comparer == null)
                throw new ArgumentNullException(nameof(comparer));

            _items.Sort(comparer);
        }

        public void SortBy<TKey>(
            Func<T, TKey> keySelector,
            bool descending = false
        ) where TKey : IComparable<TKey>
        {
            if (keySelector == null)
                throw new ArgumentNullException(nameof(keySelector));

            if (descending)
            {
                _items.Sort(
                    (x, y) => keySelector(y).CompareTo(keySelector(x))
                );
            }
            else
            {
                _items.Sort(
                    (x, y) => keySelector(x).CompareTo(keySelector(y))
                );
            }
        }

        public Task<int> SortAsync(
            Comparison<T> comparer,
            Action<string> report
        )
        {
            if (comparer == null)
                throw new ArgumentNullException(nameof(comparer));

            if (report == null)
                throw new ArgumentNullException(nameof(report));

            return Task.Run(() =>
            {
                report(
                    $"Старт сортировки " +
                    $"(поток {Environment.CurrentManagedThreadId})."
                );

                Thread.Sleep(500);

                _items.Sort(comparer);

                report(
                    $"Сортировка выполнена. " +
                    $"Обработано элементов: {_items.Count}."
                );

                return _items.Count;
            });
        }

        public void ForEach(Action<T> action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            foreach (var item in _items)
                action(item);
        }

        public List<T> FindAll(Func<T, bool> predicate)
        {
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            var result = new List<T>();

            foreach (var item in _items)
            {
                if (predicate(item))
                    result.Add(item);
            }

            return result;
        }

        public T FindExtreme(Comparison<T> comparer)
        {
            if (comparer == null)
                throw new ArgumentNullException(nameof(comparer));

            if (_items.Count == 0)
                throw new InvalidOperationException(
                    "Хранилище пусто!"
                );

            T best = _items[0];

            for (int i = 1; i < _items.Count; i++)
            {
                if (comparer(_items[i], best) > 0)
                    best = _items[i];
            }

            return best;
        }

        public IEnumerator<T> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    // ==========================================
    // СУЩНОСТИ ПРОЕКТА
    // ==========================================

    public class Author : IPrintable
    {
        public string FullName { get; set; }
        public int BirthYear { get; set; }

        public Author(string fullName, int birthYear)
        {
            FullName = fullName;
            BirthYear = birthYear;
        }

        public void PrintDetails()
        {
            Console.WriteLine(
                $"Автор: {FullName} (род. {BirthYear} г.)"
            );
        }

        public override string ToString()
        {
            return FullName;
        }
    }

    public abstract class Genre
    {
        public string Name { get; set; }
        public string Description { get; set; }

        protected Genre(string name, string description)
        {
            Name = name;
            Description = description;
        }

        public abstract string GetAccessRestrictions();

        public override string ToString()
        {
            return Name;
        }
    }

    public class FictionGenre : Genre
    {
        public bool IsAgeRestricted { get; set; }

        public FictionGenre(
            string name,
            string description,
            bool isAgeRestricted = false
        ) : base(name, description)
        {
            IsAgeRestricted = isAgeRestricted;
        }

        public override string GetAccessRestrictions()
        {
            return IsAgeRestricted
                ? "18+ (Требуется паспорт)"
                : "Без ограничений";
        }
    }

    public class NonFictionGenre : Genre
    {
        public string AcademicField { get; set; }

        public NonFictionGenre(
            string name,
            string description,
            string academicField
        ) : base(name, description)
        {
            AcademicField = academicField;
        }

        public override string GetAccessRestrictions()
        {
            return $"Научный фонд ({AcademicField}): Читальный зал.";
        }
    }

    public class PoetryGenre : Genre
    {
        public string RhymeStyle { get; set; }

        public PoetryGenre(
            string name,
            string description,
            string rhymeStyle
        ) : base(name, description)
        {
            RhymeStyle = rhymeStyle;
        }

        public override string GetAccessRestrictions()
        {
            return "Редкий поэтический фонд: Для чтения и копирования.";
        }
    }

    public class Book : IPrintable
    {
        private int _year;

        public string Title { get; set; }
        public Author BookAuthor { get; set; }
        public Genre BookGenre { get; set; }
        public string ISBN { get; set; }

        public int Year
        {
            get => _year;

            set
            {
                if (value < 800 || value > DateTime.Now.Year)
                    throw new ArgumentException(
                        "Некорректный год издания!"
                    );

                _year = value;
            }
        }

        public Book(
            string title,
            Author author,
            Genre genre,
            int year,
            string isbn
        )
        {
            Title = title;
            BookAuthor = author;
            BookGenre = genre;
            Year = year;
            ISBN = isbn;
        }

        public void PrintDetails()
        {
            Console.WriteLine(
                $"[{ISBN}] \"{Title}\" — {BookAuthor.FullName} " +
                $"({Year}) | Жанр: {BookGenre.Name}"
            );

            Console.WriteLine(
                $"   Правила доступа: {BookGenre.GetAccessRestrictions()}"
            );
        }
    }

    public class LibraryHall
    {
        public string Name { get; set; }
        public int Floor { get; set; }
        public int Capacity { get; }

        public LibraryStorage<Book> Storage { get; private set; } =
            new LibraryStorage<Book>();

        public LibraryHall(string name, int floor, int capacity)
        {
            Name = name;
            Floor = floor;
            Capacity = capacity;
        }

        public void AddBook(Book book)
        {
            if (book == null)
                throw new ArgumentNullException(nameof(book));

            if (Storage.Count >= Capacity)
                throw new LibraryException(
                    $"Зал '{Name}' переполнен " +
                    $"(максимум {Capacity} книг).",
                    "LIB-101"
                );

            if (Storage.Any(b => b.ISBN == book.ISBN))
                throw new LibraryException(
                    $"Книга с ISBN {book.ISBN} уже есть в зале '{Name}'.",
                    "LIB-102"
                );

            Storage.Add(book);
        }

        public IReadOnlyStorage<IPrintable> GetReadOnlyStorage()
        {
            return Storage;
        }

        public void ProcessStorage(
            IStorageProcessor<Book> processor
        )
        {
            foreach (var book in Storage)
            {
                processor.Process(book);
                Console.WriteLine();
            }
        }
    }

    public class Library
    {
        public string Name { get; set; }

        public List<LibraryHall> Halls { get; private set; } =
            new List<LibraryHall>();

        public Library(string name)
        {
            Name = name;
        }

        public int GetTotalBooksCount()
        {
            return Halls.Sum(h => h.Storage.Count);
        }
    }

    public class BookSearchService
    {
        private readonly Library _library;
        private readonly Logger _logger;

        public BookSearchService(
            Library library,
            Logger logger
        )
        {
            _library = library;
            _logger = logger;
        }

        public List<Book> FindByAuthor(string authorName)
        {
            _logger.Log(
                $"Выполнен поиск книг по автору: '{authorName}'"
            );

            return _library.Halls
                .SelectMany(h => h.Storage)
                .Where(b =>
                    b.BookAuthor.FullName.Contains(
                        authorName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToList();
        }

        public List<Book> FindByGenre(string genreName)
        {
            _logger.Log(
                $"Выполнен поиск книг по жанру: '{genreName}'"
            );

            return _library.Halls
                .SelectMany(h => h.Storage)
                .Where(b =>
                    b.BookGenre.Name.Equals(
                        genreName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToList();
        }
    }

    // ==========================================
    // ЗАПОЛНЕНИЕ БИБЛИОТЕКИ ДАННЫМИ
    // ==========================================

    public static class BookFactory
    {
        public static void SeedLibraryData(
            Library library,
            Logger logger,
            LibraryConfig config
        )
        {
            logger.Log("Начало инициализации данных библиотеки...");

            var hall1 = new LibraryHall(
                "Зал Художественной Литературы",
                1,
                config.MaxBooksPerHall
            );

            var hall2 = new LibraryHall(
                "Зал Научной Литературы и Поэзии",
                2,
                config.MaxBooksPerHall
            );

            var classicFiction = new FictionGenre(
                "Классическая проза",
                "Мировая классика"
            );

            var scienceNonFiction = new NonFictionGenre(
                "Популярная наука",
                "Научпоп",
                "Естествознание"
            );

            var classicPoetry = new PoetryGenre(
                "Поэзия",
                "Стихотворные произведения",
                "Силлабо-тоника"
            );

            var pushkin = new Author("Александр Пушкин", 1799);
            var dostoevsky = new Author("Федор Достоевский", 1821);
            var tolstoy = new Author("Лев Толстой", 1828);
            var gogol = new Author("Николай Гоголь", 1809);
            var hawking = new Author("Стивен Хокинг", 1942);
            var esenin = new Author("Сергей Есенин", 1895);

            var books = new List<Book>
            {
                new Book(
                    "Евгений Онегин",
                    pushkin,
                    classicFiction,
                    1833,
                    "978-5-00001-001"
                ),

                new Book(
                    "Капитанская дочка",
                    pushkin,
                    classicFiction,
                    1836,
                    "978-5-00001-002"
                ),

                new Book(
                    "Преступление и наказание",
                    dostoevsky,
                    classicFiction,
                    1866,
                    "978-5-00002-001"
                ),

                new Book(
                    "Идиот",
                    dostoevsky,
                    classicFiction,
                    1869,
                    "978-5-00002-002"
                ),

                new Book(
                    "Война и мир. Том 1",
                    tolstoy,
                    classicFiction,
                    1869,
                    "978-5-00003-001"
                ),

                new Book(
                    "Мертвые души",
                    gogol,
                    classicFiction,
                    1842,
                    "978-5-00004-001"
                ),

                new Book(
                    "Краткая история времени",
                    hawking,
                    scienceNonFiction,
                    1988,
                    "978-5-00006-001"
                ),

                new Book(
                    "Исповедь хулигана",
                    esenin,
                    classicPoetry,
                    1921,
                    "978-5-00008-001"
                )
            };

            foreach (var book in books)
            {
                if (book.BookGenre is FictionGenre)
                    hall1.AddBook(book);
                else
                    hall2.AddBook(book);
            }

            library.Halls.Add(hall1);
            library.Halls.Add(hall2);

            logger.Log(
                $"Инициализация завершена. " +
                $"Загружено книг: {library.GetTotalBooksCount()}"
            );
        }
    }

    // ==========================================
    // ГЛАВНОЕ МЕНЮ И ТОЧКА ВХОДА
    // ==========================================

    internal class Program
    {
        private static void SafeClear()
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
                // Игнорируем ошибку очистки консоли
            }
        }

        private static void LogStandard(
            Logger logger,
            Exception ex
        )
        {
            logger.Log(
                $"[СТАНДАРТНОЕ ИСКЛЮЧЕНИЕ " +
                $"{ex.GetType().Name}] {ex.Message}"
            );
        }

        private static async Task Main(string[] args)
        {
            Console.OutputEncoding =
                System.Text.Encoding.UTF8;

            var logger = new Logger();

            ILogTarget consoleTarget = new ConsoleLogTarget();
            logger.LogEvent += consoleTarget.WriteLog;

            LibraryConfig config;

            try
            {
                string configPath = Path.Combine(
                    AppContext.BaseDirectory,
                    "library_config.json"
                );

                config = LibraryConfig.Load(configPath);

                logger.Log("Конфигурация успешно загружена.");
            }
            catch (FileNotFoundException ex)
            {
                LogStandard(logger, ex);

                logger.Log(
                    "Файл конфигурации не найден. " +
                    "Используются настройки по умолчанию."
                );

                config = new LibraryConfig();
            }
            catch (UnauthorizedAccessException ex)
            {
                LogStandard(logger, ex);

                logger.Log(
                    "Нет доступа к файлу конфигурации. " +
                    "Используются настройки по умолчанию."
                );

                config = new LibraryConfig();
            }
            catch (JsonException ex)
            {
                LogStandard(logger, ex);

                logger.Log(
                    "Ошибка формата JSON. " +
                    "Используются настройки по умолчанию."
                );

                config = new LibraryConfig();
            }
            catch (IOException ex)
            {
                LogStandard(logger, ex);

                logger.Log(
                    "Ошибка чтения конфигурации. " +
                    "Используются настройки по умолчанию."
                );

                config = new LibraryConfig();
            }
            catch (LibraryException ex)
            {
                ex.Report(logger);

                logger.Log(
                    "Некорректные настройки библиотеки. " +
                    "Используются настройки по умолчанию."
                );

                config = new LibraryConfig();
            }

            ILogTarget fileTarget =
                new FileLogTarget(config.LogFilePath);

            logger.LogEvent += fileTarget.WriteLog;

            logger.Log("Приложение 'Библиотека' успешно запущено.");

            var library = new Library(config.LibraryName);

            try
            {
                BookFactory.SeedLibraryData(
                    library,
                    logger,
                    config
                );
            }
            catch (LibraryException ex)
            {
                ex.Report(logger);

                logger.Log(
                    "Запуск невозможен из-за ошибки инициализации данных."
                );

                return;
            }

            var searchService =
                new BookSearchService(library, logger);

            bool exit = false;

            while (!exit)
            {
                SafeClear();

                Console.WriteLine(
                    $"=== СИСТЕМА УПРАВЛЕНИЯ ФОНДОМ: " +
                    $"{library.Name.ToUpper()} ==="
                );

                Console.WriteLine(
                    $"Всего книг в базе: {library.GetTotalBooksCount()}"
                );

                Console.WriteLine(
                    "-------------------------------------------------------"
                );

                Console.WriteLine("1. Посмотреть каталог книг");
                Console.WriteLine(
                    "2. Сортировка книг (асинхронно, отдельный поток)"
                );
                Console.WriteLine(
                    "3. Фильтрация и поиск (Action/Func)"
                );
                Console.WriteLine("4. Найти книги по автору");
                Console.WriteLine("5. Найти книги по жанру");
                Console.WriteLine("6. Добавить книгу");
                Console.WriteLine("7. Экспорт каталога в XML");
                Console.WriteLine("0. Выход");

                Console.Write("\nВыберите пункт меню: ");

                string choice = Console.ReadLine() ?? "";

                try
                {
                    switch (choice)
                    {
                        case "1":
                            logger.Log(
                                "Пользователь открыл полный каталог."
                            );

                            ShowAllCatalog(library);
                            break;

                        case "2":
                            logger.Log(
                                "Пользователь перешел в меню сортировки."
                            );

                            await SortCatalogMenuAsync(
                                library,
                                logger
                            );
                            break;

                        case "3":
                            logger.Log(
                                "Пользователь запустил демонстрацию Action/Func."
                            );

                            ActionAndFuncDemoMenu(
                                library,
                                logger
                            );
                            break;

                        case "4":
                            SearchByAuthorMenu(searchService);
                            break;

                        case "5":
                            SearchByGenreMenu(searchService);
                            break;

                        case "6":
                            AddBookMenu(library, logger);
                            break;

                        case "7":
                            ExportCatalogMenu(
                                library,
                                logger,
                                config
                            );
                            break;

                        case "0":
                            logger.Log(
                                "Завершение работы приложения."
                            );

                            exit = true;
                            break;

                        default:
                            logger.Log(
                                $"Неверный пункт меню: '{choice}'."
                            );

                            Console.WriteLine(
                                "Неверный ввод! Нажмите ENTER для продолжения..."
                            );

                            Console.ReadLine();
                            break;
                    }
                }
                catch (LibraryException ex)
                {
                    ex.Report(logger);

                    Console.WriteLine(
                        $"Ошибка: {ex.Message}\nНажмите ENTER..."
                    );

                    Console.ReadLine();
                }
                catch (Exception ex)
                {
                    logger.Log(
                        $"[НЕПРЕДВИДЕННАЯ ОШИБКА " +
                        $"{ex.GetType().Name}] {ex.Message}"
                    );

                    Console.WriteLine(
                        "Произошла непредвиденная ошибка. Нажмите ENTER..."
                    );

                    Console.ReadLine();
                }
            }

            logger.LogEvent -= consoleTarget.WriteLog;
            logger.LogEvent -= fileTarget.WriteLog;
        }

        private static void ShowAllCatalog(Library library)
        {
            SafeClear();

            Console.WriteLine("=== ПОЛНЫЙ КАТАЛОГ ===\n");

            IStorageProcessor<IPrintable> generalProcessor =
                new BasePrintProcessor();

            foreach (var hall in library.Halls)
            {
                Console.WriteLine(
                    $"\n>>> {hall.Name} (Этаж {hall.Floor})"
                );

                hall.ProcessStorage(generalProcessor);
            }

            Console.WriteLine(
                "\nНажмите ENTER для возврата в меню..."
            );

            Console.ReadLine();
        }

        private static Comparison<Book> ByKey<TKey>(
            Func<Book, TKey> key,
            bool descending = false
        ) where TKey : IComparable<TKey>
        {
            if (descending)
                return (x, y) => key(y).CompareTo(key(x));

            return (x, y) => key(x).CompareTo(key(y));
        }

        private static async Task SortCatalogMenuAsync(
            Library library,
            Logger logger
        )
        {
            SafeClear();

            Console.WriteLine("=== СОРТИРОВКА КОЛЛЕКЦИИ ===");
            Console.WriteLine("1. По названию (Func)");
            Console.WriteLine("2. По году издания (Comparison)");
            Console.WriteLine("3. По году, по убыванию (Func)");

            Console.Write("\nВыберите режим: ");

            string choice = Console.ReadLine() ?? "";

            Comparison<Book> comparer = null;

            if (choice == "1")
                comparer = ByKey(b => b.Title);
            else if (choice == "2")
                comparer = (b1, b2) =>
                    b1.Year.CompareTo(b2.Year);
            else if (choice == "3")
                comparer = ByKey(
                    b => b.Year,
                    descending: true
                );

            if (comparer == null)
            {
                logger.Log(
                    "Сортировка отменена: неверный режим."
                );

                Console.WriteLine(
                    "Неверный режим! Нажмите ENTER..."
                );

                Console.ReadLine();
                return;
            }

            logger.Log(
                $"Сортировка запущена из основного потока " +
                $"{Environment.CurrentManagedThreadId}, режим {choice}."
            );

            Console.WriteLine(
                "\nСортировка выполняется в фоне..."
            );

            using (var sortLog = new SortLogWorker(logger))
            {
                var tasks = library.Halls
                    .Select(h =>
                        h.Storage.SortAsync(
                            comparer,
                            msg => sortLog.Post(
                                $"[{h.Name}] {msg}"
                            )
                        )
                    )
                    .ToList();

                int[] counts = await Task.WhenAll(tasks);

                sortLog.Post(
                    $"Всего обработано элементов по всем залам: " +
                    $"{counts.Sum()}."
                );
            }

            logger.Log("Сортировка каталога завершена.");

            ShowAllCatalog(library);
        }

        private static void ActionAndFuncDemoMenu(
            Library library,
            Logger logger
        )
        {
            SafeClear();

            Func<Book, bool> isOld =
                b => b.Year < 1850;

            Action<Book> printShort =
                b => Console.WriteLine(
                    $" - {b.Title} ({b.Year})"
                );

            Comparison<Book> byYear =
                (b1, b2) => b1.Year.CompareTo(b2.Year);

            foreach (var hall in library.Halls)
            {
                Console.WriteLine($">>> {hall.Name}");

                Console.WriteLine(
                    "Книги до 1850 года (Func + Action):"
                );

                foreach (var b in hall.Storage.FindAll(isOld))
                    printShort(b);

                Console.WriteLine(
                    "Все книги зала (Action):"
                );

                hall.Storage.ForEach(printShort);

                var newest = hall.Storage.FindExtreme(byYear);

                Console.WriteLine(
                    $"Самая новая книга: " +
                    $"{newest.Title} ({newest.Year})\n"
                );
            }

            logger.Log(
                "Выполнена демонстрация Action/Func/Comparison."
            );

            Console.WriteLine("Нажмите ENTER...");
            Console.ReadLine();
        }

        private static void AddBookMenu(
            Library library,
            Logger logger
        )
        {
            SafeClear();

            Console.WriteLine("=== ДОБАВЛЕНИЕ КНИГИ ===");

            try
            {
                var genres = library.Halls
                    .SelectMany(h => h.Storage)
                    .Select(b => b.BookGenre)
                    .Distinct()
                    .ToList();

                for (int i = 0; i < genres.Count; i++)
                    Console.WriteLine(
                        $"{i + 1}. {genres[i].Name}"
                    );

                Console.Write("Номер жанра: ");

                int genreIndex =
                    int.Parse(Console.ReadLine() ?? "") - 1;

                if (genreIndex < 0 || genreIndex >= genres.Count)
                    throw new ArgumentOutOfRangeException(nameof(genreIndex));

                Genre genre = genres[genreIndex];

                Console.Write("Название: ");
                string title = Console.ReadLine() ?? "";

                if (string.IsNullOrWhiteSpace(title))
                    throw new LibraryException(
                        "Название книги не может быть пустым.",
                        "LIB-103"
                    );

                Console.Write("Автор (ФИО): ");
                string authorName = Console.ReadLine() ?? "";

                if (string.IsNullOrWhiteSpace(authorName))
                    throw new LibraryException(
                        "Имя автора не может быть пустым.",
                        "LIB-104"
                    );

                Console.Write("Год рождения автора: ");
                int birthYear =
                    int.Parse(Console.ReadLine() ?? "");

                Console.Write("Год издания книги: ");
                int year =
                    int.Parse(Console.ReadLine() ?? "");

                Console.Write("ISBN: ");
                string isbn = Console.ReadLine() ?? "";

                if (string.IsNullOrWhiteSpace(isbn))
                    throw new LibraryException(
                        "ISBN не может быть пустым.",
                        "LIB-105"
                    );

                var book = new Book(
                    title,
                    new Author(authorName, birthYear),
                    genre,
                    year,
                    isbn
                );

                var hall = genre is FictionGenre
                    ? library.Halls[0]
                    : library.Halls[1];

                hall.AddBook(book);

                logger.Log(
                    $"Добавлена книга '{title}' в зал '{hall.Name}'."
                );

                Console.WriteLine("Книга добавлена!");
            }
            catch (FormatException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine("Ошибка: нужно ввести число.");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine("Ошибка: такого номера жанра нет.");
            }
            catch (ArgumentException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine($"Ошибка данных: {ex.Message}");
            }
            catch (LibraryException ex)
            {
                ex.Report(logger);
                Console.WriteLine($"Ошибка: {ex.Message}");
            }

            Console.WriteLine("Нажмите ENTER...");
            Console.ReadLine();
        }

        // ==========================================
        // ЭКСПОРТ КАТАЛОГА В XML
        // ==========================================

        private static void ExportCatalogMenu(
            Library library,
            Logger logger,
            LibraryConfig config
        )
        {
            SafeClear();

            try
            {
                // Получаем книги из всех залов библиотеки.
                var books = library.Halls
                    .SelectMany(h => h.Storage)
                    .ToList();

                // Создаем XML-сериализатор.
                ICollectionSerializer<Book> serializer =
                    new XmlBookSerializer();

                // Преобразуем коллекцию книг в XML.
                string xml = serializer.Serialize(books);

                // Определяем полный путь к файлу.
                string exportPath = Path.IsPathRooted(config.ExportFilePath)
                    ? config.ExportFilePath
                    : Path.Combine(
                        AppContext.BaseDirectory,
                        config.ExportFilePath
                    );

                // Создаем каталог, если он отсутствует.
                string directory = Path.GetDirectoryName(exportPath);

                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                // Записываем настоящий XML-документ.
                File.WriteAllText(
                    exportPath,
                    xml,
                    System.Text.Encoding.UTF8
                );

                logger.Log(
                    $"Каталог успешно сериализован в формат " +
                    $"{serializer.FormatName}. Файл: '{exportPath}'."
                );

                Console.WriteLine(
                    "Каталог успешно экспортирован в XML!"
                );

                Console.WriteLine(
                    $"Количество книг: {books.Count}"
                );

                Console.WriteLine(
                    $"Файл: {exportPath}"
                );
            }
            catch (UnauthorizedAccessException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine("Нет доступа к файлу экспорта.");
            }
            catch (IOException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine("Не удалось записать XML-файл.");
            }
            catch (LibraryException ex)
            {
                ex.Report(logger);
                Console.WriteLine(
                    $"Ошибка сериализации: {ex.Message}"
                );
            }
            catch (InvalidOperationException ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine(
                    $"Ошибка создания XML: {ex.Message}"
                );
            }
            catch (Exception ex)
            {
                LogStandard(logger, ex);
                Console.WriteLine(
                    "Произошла ошибка при экспорте каталога."
                );
            }

            Console.WriteLine("\nНажмите ENTER...");
            Console.ReadLine();
        }

        private static void SearchByAuthorMenu(
            BookSearchService searchService
        )
        {
            SafeClear();

            Console.Write("Введите автора: ");

            string query = Console.ReadLine() ?? "";

            var results =
                searchService.FindByAuthor(query);

            Console.WriteLine(
                $"\nНайдено: {results.Count}\n"
            );

            foreach (var b in results)
            {
                b.PrintDetails();
                Console.WriteLine();
            }

            Console.ReadLine();
        }

        private static void SearchByGenreMenu(
            BookSearchService searchService
        )
        {
            SafeClear();

            Console.Write("Введите жанр: ");

            string query = Console.ReadLine() ?? "";

            var results =
                searchService.FindByGenre(query);

            Console.WriteLine(
                $"\nНайдено: {results.Count}\n"
            );

            foreach (var b in results)
            {
                b.PrintDetails();
                Console.WriteLine();
            }

            Console.ReadLine();
        }
    }
}

