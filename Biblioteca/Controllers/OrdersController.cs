using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class OrdersController : Controller
{
    private readonly BibliotecaContext _context;

    public OrdersController(BibliotecaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? customerId)
    {
        var orders = _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .AsQueryable();

        if (customerId.HasValue)
            orders = orders.Where(o =>
                o.CustomerID == customerId.Value);

        ViewData["Customers"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", customerId);

        return View(await orders
            .OrderByDescending(o => o.OrderDate)
            .AsNoTracking()
            .ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        var order = await _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .FirstOrDefaultAsync(o => o.OrderID == id);

        if (order == null)
            return NotFound();

        return View(order);
    }

    private void LoadLists(Order order)
    {
        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", order.CustomerID);

        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title),
            "ID", "Title", order.BookID);
    }

    public IActionResult Create()
    {
        var order = new Order
        {
            OrderDate = DateTime.Today
        };

        LoadLists(order);

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("CustomerID,BookID,OrderDate")] Order order)
    {
        ModelState.Remove("Customer");
        ModelState.Remove("Book");

        if (ModelState.IsValid)
        {
            _context.Order.Add(order);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        LoadLists(order);
        return View(order);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var order = await _context.Order.FindAsync(id);

        if (order == null)
            return NotFound();

        LoadLists(order);

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("OrderID,CustomerID,BookID,OrderDate")] Order input)
    {
        if (id != input.OrderID)
            return NotFound();

        var order = await _context.Order.FindAsync(id);

        if (order == null)
            return NotFound();

        ModelState.Remove("Customer");
        ModelState.Remove("Book");

        if (ModelState.IsValid)
        {
            order.CustomerID = input.CustomerID;
            order.BookID = input.BookID;
            order.OrderDate = input.OrderDate;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        LoadLists(input);
        return View(input);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        var order = await _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .FirstOrDefaultAsync(o => o.OrderID == id);

        if (order == null)
            return NotFound();

        return View(order);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await _context.Order.FindAsync(id);

        if (order != null)
        {
            _context.Order.Remove(order);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}