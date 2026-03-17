using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PerfumeStore.Models;
using Microsoft.AspNetCore.Authorization;

namespace PerfumeStore.Controllers
{
    public class PerfumesController : Controller
    {
        private readonly PerfumeStoreContext _context;

        public PerfumesController(PerfumeStoreContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var perfumeStoreContext = _context.Perfumes.Include(p => p.Brand).Include(p => p.Category);
            return View(await perfumeStoreContext.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfume = await _context.Perfumes
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.PerfumeId == id);

            if (perfume == null)
            {
                return NotFound();
            }

            ViewBag.Reviews = await _context.Reviews
                .Where(r => r.PerfumeId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(perfume);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewData["BrandId"] = new SelectList(_context.Brands, "BrandId", "BrandId");
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryId");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("PerfumeId,Name,BrandId,CategoryId,Price,Volume,StockQuantity,Description")] Perfume perfume)
        {
            if (ModelState.IsValid)
            {
                _context.Add(perfume);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["BrandId"] = new SelectList(_context.Brands, "BrandId", "BrandId", perfume.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryId", perfume.CategoryId);
            return View(perfume);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfume = await _context.Perfumes.FindAsync(id);
            if (perfume == null)
            {
                return NotFound();
            }
            ViewData["BrandId"] = new SelectList(_context.Brands, "BrandId", "BrandId", perfume.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryId", perfume.CategoryId);
            return View(perfume);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("PerfumeId,Name,BrandId,CategoryId,Price,Volume,StockQuantity,Description")] Perfume perfume)
        {
            if (id != perfume.PerfumeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(perfume);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PerfumeExists(perfume.PerfumeId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["BrandId"] = new SelectList(_context.Brands, "BrandId", "BrandId", perfume.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryId", perfume.CategoryId);
            return View(perfume);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var perfume = await _context.Perfumes
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.PerfumeId == id);
            if (perfume == null)
            {
                return NotFound();
            }

            return View(perfume);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var perfume = await _context.Perfumes.FindAsync(id);
            if (perfume != null)
            {
                _context.Perfumes.Remove(perfume);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Buy(int perfumeId, int quantity)
        {
            var userName = User.Identity.Name;

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_AddOrder @PerfumeId = {0}, @CustomerName = {1}, @Quantity = {2}",
                    perfumeId, userName, quantity);

                TempData["SuccessMessage"] = $"Замовлення успішно оформлено! Ви придбали {quantity} шт.";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Помилка при оформленні замовлення. Можливо, на складі недостатньо товару.";
            }

            return RedirectToAction(nameof(Details), new { id = perfumeId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int perfumeId, string authorName, int rating, string comment)
        {
            var name = string.IsNullOrWhiteSpace(authorName) ? "Гість" : authorName;

            var review = new Review
            {
                PerfumeId = perfumeId,
                AuthorName = name,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.Now
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Дякуємо! Ваш відгук успішно додано.";
            return RedirectToAction(nameof(Details), new { id = perfumeId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Restock(int perfumeId, int addedQuantity)
        {
            if (addedQuantity <= 0)
            {
                TempData["ErrorMessage"] = "Кількість для поповнення має бути більшою за нуль.";
                return RedirectToAction(nameof(Details), new { id = perfumeId });
            }

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_RestockPerfume @PerfumeId = {0}, @AddedQuantity = {1}",
                    perfumeId, addedQuantity);

                TempData["SuccessMessage"] = $"Склад успішно поповнено на {addedQuantity} шт.!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Виникла помилка при спробі поповнити склад.";
            }

            return RedirectToAction(nameof(Details), new { id = perfumeId });
        }

        public async Task<IActionResult> Top5()
        {
            var topSales = await _context.Orders
                .GroupBy(o => o.PerfumeId)
                .Select(g => new {
                    PerfumeId = g.Key,
                    TotalSold = g.Sum(o => o.Quantity)
                })
                .OrderByDescending(x => x.TotalSold)
                .Take(5)
                .ToListAsync();

            var topPerfumeIds = topSales.Select(t => t.PerfumeId).ToList();

            var perfumes = await _context.Perfumes
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => topPerfumeIds.Contains(p.PerfumeId))
                .ToListAsync();

            var sortedPerfumes = perfumes.OrderBy(p => topPerfumeIds.IndexOf(p.PerfumeId)).ToList();

            ViewBag.SalesData = topSales.ToDictionary(k => k.PerfumeId, v => v.TotalSold);

            return View(sortedPerfumes);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AllOrders()
        {
            var orders = await _context.Orders
                .Include(o => o.Perfume)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        private bool PerfumeExists(int id)
        {
            return _context.Perfumes.Any(e => e.PerfumeId == id);
        }
    }
}