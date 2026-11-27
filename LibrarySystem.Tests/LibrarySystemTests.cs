using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using LibrarySystem;

namespace LibrarySystem.Tests
{
    [TestFixture]
    public class LibrarySystemTests
    {
        private LibraryStorage<Book> _storage;
        private Author _author;
        private FictionGenre _genre;

        private Book _book1;
        private Book _book2;
        private Book _book3;

        [SetUp]
        public void SetUp()
        {
            _storage = new LibraryStorage<Book>();

            _author = new Author("Александр Пушкин", 1799);

            _genre = new FictionGenre(
                "Классика",
                "Художественная литература"
            );

            _book1 = new Book(
                "Война и мир",
                _author,
                _genre,
                2000,
                "ISBN-001"
            );

            _book2 = new Book(
                "Анна Каренина",
                _author,
                _genre,
                1990,
                "ISBN-002"
            );

            _book3 = new Book(
                "Евгений Онегин",
                _author,
                _genre,
                2010,
                "ISBN-003"
            );

            _storage.Add(_book1);
            _storage.Add(_book2);
            _storage.Add(_book3);
        }

        [TearDown]
        public void TearDown()
        {
            _storage = null;
            _author = null;
            _genre = null;
            _book1 = null;
            _book2 = null;
            _book3 = null;
        }

        // 1. Проверка добавления книги
        [Test]
        public void Add_IncreasesCount()
        {
            int oldCount = _storage.Count;

            var book = new Book(
                "Новая книга",
                _author,
                _genre,
                2020,
                "ISBN-004"
            );

            _storage.Add(book);

            Assert.That(
                _storage.Count,
                Is.EqualTo(oldCount + 1)
            );
        }

        // 2. Проверка добавления null
        [Test]
        public void Add_Null_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => _storage.Add(null)
            );
        }

        // 3. Получение книги по индексу
        [Test]
        public void GetAt_ReturnsCorrectBook()
        {
            Assert.That(
                _storage.GetAt(0),
                Is.EqualTo(_book1)
            );
        }

        // 4. Отрицательный индекс
        [Test]
        public void GetAt_NegativeIndex_ThrowsException()
        {
            Assert.Throws<IndexOutOfRangeException>(
                () => _storage.GetAt(-1)
            );
        }

        // 5. Индекс за пределами коллекции
        [Test]
        public void GetAt_IndexOutOfRange_ThrowsException()
        {
            Assert.Throws<IndexOutOfRangeException>(
                () => _storage.GetAt(10)
            );
        }

        // 6. Сортировка по году
        [Test]
        public void Sort_OrdersBooksByYear()
        {
            _storage.Sort(
                (a, b) => a.Year.CompareTo(b.Year)
            );

            Assert.That(
                _storage.GetAt(0).Year,
                Is.EqualTo(1990)
            );

            Assert.That(
                _storage.GetAt(2).Year,
                Is.EqualTo(2010)
            );
        }

        // 7. Сортировка по названию
        [Test]
        public void SortBy_OrdersBooksByTitle()
        {
            _storage.SortBy(b => b.Title);

            Assert.That(
                _storage.GetAt(0).Title,
                Is.EqualTo("Анна Каренина")
            );
        }

        // 8. Сортировка по убыванию
        [Test]
        public void SortByDescending_OrdersCorrectly()
        {
            _storage.SortBy(
                b => b.Year,
                descending: true
            );

            Assert.That(
                _storage.GetAt(0).Year,
                Is.EqualTo(2010)
            );
        }

        // 9. Поиск книг по условию
        [Test]
        public void FindAll_ReturnsMatchingBooks()
        {
            var result = _storage.FindAll(
                b => b.Year > 2000
            );

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(
                result[0].Title,
                Is.EqualTo("Евгений Онегин")
            );
        }

        // 10. Проверка ForEach
        [Test]
        public void ForEach_ProcessesAllBooks()
        {
            int counter = 0;

            _storage.ForEach(b => counter++);

            Assert.That(counter, Is.EqualTo(3));
        }

        // 11. Поиск самой новой книги
        [Test]
        public void FindExtreme_ReturnsNewestBook()
        {
            var result = _storage.FindExtreme(
                (a, b) => a.Year.CompareTo(b.Year)
            );

            Assert.That(result, Is.EqualTo(_book3));
        }

        // 12. Поиск в пустой коллекции
        [Test]
        public void FindExtreme_EmptyStorage_ThrowsException()
        {
            var emptyStorage = new LibraryStorage<Book>();

            Assert.Throws<InvalidOperationException>(
                () => emptyStorage.FindExtreme(
                    (a, b) => a.Year.CompareTo(b.Year)
                )
            );
        }

        // 13. Обычный художественный жанр
        [Test]
        public void FictionGenre_NoAgeRestriction()
        {
            var genre = new FictionGenre(
                "Роман",
                "Описание",
                false
            );

            Assert.That(
                genre.GetAccessRestrictions(),
                Is.EqualTo("Без ограничений")
            );
        }

        // 14. Художественный жанр с ограничением
        [Test]
        public void FictionGenre_AgeRestricted()
        {
            var genre = new FictionGenre(
                "Роман",
                "Описание",
                true
            );

            StringAssert.Contains(
                "18+",
                genre.GetAccessRestrictions()
            );
        }

        // 15. Научный жанр
        [Test]
        public void NonFictionGenre_ReturnsAcademicField()
        {
            var genre = new NonFictionGenre(
                "Наука",
                "Описание",
                "Физика"
            );

            StringAssert.Contains(
                "Физика",
                genre.GetAccessRestrictions()
            );
        }

        // 16. Поэтический жанр
        [Test]
        public void PoetryGenre_ReturnsRestrictions()
        {
            var genre = new PoetryGenre(
                "Поэзия",
                "Описание",
                "Рифма"
            );

            StringAssert.Contains(
                "поэтический фонд",
                genre.GetAccessRestrictions()
            );
        }

        // 17. Проверка неправильного года издания
        [Test]
        public void Book_InvalidYear_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => new Book(
                    "Неверная книга",
                    _author,
                    _genre,
                    700,
                    "ISBN-005"
                )
            );
        }

        // 18. Добавление книги в зал
        [Test]
        public void LibraryHall_AddBook_IncreasesCount()
        {
            var hall = new LibraryHall(
                "Художественный зал",
                1,
                5
            );

            hall.AddBook(_book1);

            Assert.That(
                hall.Storage.Count,
                Is.EqualTo(1)
            );
        }

        // 19. Проверка вместимости зала
        [Test]
        public void LibraryHall_FullCapacity_ThrowsException()
        {
            var hall = new LibraryHall(
                "Маленький зал",
                1,
                1
            );

            hall.AddBook(_book1);

            Assert.Throws<LibraryException>(
                () => hall.AddBook(_book2)
            );
        }

        // 20. Проверка дублирования ISBN
        [Test]
        public void LibraryHall_DuplicateISBN_ThrowsException()
        {
            var hall = new LibraryHall(
                "Зал",
                1,
                5
            );

            hall.AddBook(_book1);

            var duplicate = new Book(
                "Другая книга",
                _author,
                _genre,
                2020,
                "ISBN-001"
            );

            Assert.Throws<LibraryException>(
                () => hall.AddBook(duplicate)
            );
        }

        // 21. Подсчет книг в библиотеке
        [Test]
        public void Library_GetTotalBooksCount_ReturnsCorrectCount()
        {
            var library = new Library("Библиотека");

            var hall = new LibraryHall(
                "Зал",
                1,
                5
            );

            hall.AddBook(_book1);
            hall.AddBook(_book2);

            library.Halls.Add(hall);

            Assert.That(
                library.GetTotalBooksCount(),
                Is.EqualTo(2)
            );
        }

        // 22. Поиск по автору
        [Test]
        public void BookSearchService_FindByAuthor_ReturnsBooks()
        {
            var library = new Library("Библиотека");

            var hall = new LibraryHall(
                "Зал",
                1,
                5
            );

            hall.AddBook(_book1);
            library.Halls.Add(hall);

            var logger = new Logger();

            var service = new BookSearchService(
                library,
                logger
            );

            var result = service.FindByAuthor("Пушкин");

            Assert.That(result.Count, Is.EqualTo(1));
        }

        // 23. Поиск по жанру
        [Test]
        public void BookSearchService_FindByGenre_ReturnsBooks()
        {
            var library = new Library("Библиотека");

            var hall = new LibraryHall(
                "Зал",
                1,
                5
            );

            hall.AddBook(_book1);
            library.Halls.Add(hall);

            var logger = new Logger();

            var service = new BookSearchService(
                library,
                logger
            );

            var result = service.FindByGenre("Классика");

            Assert.That(result.Count, Is.EqualTo(1));
        }

        // 24. Сериализация в XML
        [Test]
        public void XmlSerializer_Serialize_ReturnsXml()
        {
            var serializer = new XmlBookSerializer();

            string xml = serializer.Serialize(
                new List<Book> { _book1 }
            );

            Assert.That(xml, Is.Not.Null.And.Not.Empty);

            StringAssert.Contains(
                "Война и мир",
                xml
            );
        }

        // 25. Десериализация из XML
        [Test]
        public void XmlSerializer_Deserialize_ReturnsBook()
        {
            var serializer = new XmlBookSerializer();

            string xml = serializer.Serialize(
                new List<Book> { _book1 }
            );

            var result = serializer.Deserialize(xml);

            Assert.That(result.Count, Is.EqualTo(1));

            Assert.That(
                result[0].Title,
                Is.EqualTo(_book1.Title)
            );

            Assert.That(
                result[0].Year,
                Is.EqualTo(_book1.Year)
            );
        }

        // 26. Сериализация null
        [Test]
        public void XmlSerializer_Null_ThrowsException()
        {
            var serializer = new XmlBookSerializer();

            Assert.Throws<ArgumentNullException>(
                () => serializer.Serialize(null)
            );
        }

        // 27. Десериализация пустой строки
        [Test]
        public void XmlSerializer_EmptyData_ThrowsException()
        {
            var serializer = new XmlBookSerializer();

            Assert.Throws<LibraryException>(
                () => serializer.Deserialize("")
            );
        }

        // 28. Проверка события логгера
        [Test]
        public void Logger_Log_RaisesEvent()
        {
            var logger = new Logger();

            bool eventRaised = false;

            logger.LogEvent += (sender, args) =>
            {
                eventRaised = true;
            };

            logger.Log("Тестовое сообщение");

            Assert.That(eventRaised, Is.True);
        }
    }
}