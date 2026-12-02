using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

public class BooksController : Controller
{
    private readonly BibliotecaContext _context;
    private readonly ILogger<BooksController> _logger;

    public BooksController(
        BibliotecaContext context,
        ILogger<BooksController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: Books
    public async Task<IActionResult> Index(
    string? sortOrder,
    string? currentFilter,
    string? searchString,
    int? pageNumber,
    decimal? minPrice,
    decimal? maxPrice)
    {
        ViewData["CurrentSort"] = sortOrder;

        ViewData["TitleSortParm"] =
            sortOrder == "title" ? "title_desc" : "title";

        ViewData["PriceSortParm"] =
            sortOrder == "price" ? "price_desc" : "price";

        ViewData["AuthorSortParm"] =
            sortOrder == "author" ? "author_desc" : "author";

        ViewData["MinPrice"] = minPrice;
        ViewData["MaxPrice"] = maxPrice;

        if (searchString != null)
            pageNumber = 1;
        else
            searchString = currentFilter;

        ViewData["CurrentFilter"] = searchString;

        var books = _context.Book.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            books = books.Where(b =>
                b.Title.Contains(searchString));
        }

        if (minPrice.HasValue)
        {
            books = books.Where(b =>
                b.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            books = books.Where(b =>
                b.Price <= maxPrice.Value);
        }
        var sortedBooks = sortOrder switch
        {
            "title" => books.OrderBy(b => b.Title),

            "title_desc" =>
                books.OrderByDescending(b => b.Title),

            "price" => books.OrderBy(b => b.Price),

            "price_desc" =>
                books.OrderByDescending(b => b.Price),

            "author" => books
                .OrderBy(b => b.Author!.LastName)
                .ThenBy(b => b.Author!.FirstName),

            "author_desc" => books
                .OrderByDescending(b => b.Author!.LastName)
                .ThenByDescending(b => b.Author!.FirstName),

            _ => books.OrderByDescending(b => b.Price)
        };
        var rows = sortedBooks.ThenBy(b => b.ID)
        .Select(b => new BookListItem(
                b.ID,
                b.Title,
                b.Author != null
                    ? b.Author.FirstName + " " + b.Author.LastName
                    : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price,
                b.Orders.Count));

        const int pageSize = 8;

        return View(await PaginatedList<BookListItem>
            .CreateAsync(rows, Math.Max(1, pageNumber ?? 1), pageSize));
    }

    // GET: Books/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders)
                .ThenInclude(o => o.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.ID == id);

        if (book == null)
            return NotFound();

        return View(book);
    }

    // GET: Books/Create
    public IActionResult Create()
    {
        ViewData["AuthorID"] = new SelectList(
            _context.Author.OrderBy(a => a.LastName),
            "ID", "FullName");

        ViewData["GenreID"] = new SelectList(
            _context.Genre.OrderBy(g => g.Name),
            "ID", "Name");

        return View();
    }

    // POST: Books/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Title,Year,Price,Description,AuthorID,GenreID")]
        Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ViewData["AuthorID"] = new SelectList(
            _context.Author.OrderBy(a => a.LastName),
            "ID", "FullName", book.AuthorID);

        ViewData["GenreID"] = new SelectList(
            _context.Genre.OrderBy(g => g.Name),
            "ID", "Name", book.GenreID);

        return View(book);
    }

    // GET: Books/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var book = await _context.Book.FindAsync(id);

        if (book == null)
            return NotFound();

        var vm = new BookEditViewModel
        {
            ID = book.ID,
            Title = book.Title,
            Price = book.Price,
            AuthorID = book.AuthorID,
            GenreID = book.GenreID
        };

        ViewData["AuthorID"] = new SelectList(
            _context.Author.OrderBy(a => a.LastName),
            "ID", "FullName", vm.AuthorID);

        ViewData["GenreID"] = new SelectList(
            _context.Genre.OrderBy(g => g.Name),
            "ID", "Name", vm.GenreID);

        return View(vm);
    }

    // POST: Books/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, BookEditViewModel vm)
    {
        if (id != vm.ID)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["AuthorID"] = new SelectList(
                _context.Author.OrderBy(a => a.LastName),
                "ID", "FullName", vm.AuthorID);

            ViewData["GenreID"] = new SelectList(
                _context.Genre.OrderBy(g => g.Name),
                "ID", "Name", vm.GenreID);

            return View(vm);
        }

        var book = await _context.Book.FindAsync(id);

        if (book == null)
            return NotFound();

        book.Title = vm.Title;
        book.Price = vm.Price;
        book.AuthorID = vm.AuthorID;
        book.GenreID = vm.GenreID;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // GET: Books/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .FirstOrDefaultAsync(b => b.ID == id);

        if (book == null)
            return NotFound();

        return View(book);
    }

    // POST: Books/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var book = await _context.Book.FindAsync(id);

        if (book != null)
        {
            _context.Book.Remove(book);
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private bool BookExists(int? id)
    {
        return _context.Book.Any(e => e.ID == id);
    }
}