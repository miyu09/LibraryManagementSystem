using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Controllers
{
    public class FinesController : Controller
    {
        private readonly LibraryDbContext _context;

        public FinesController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: Fines --- ***แก้ไขส่วนนี้***
        public async Task<IActionResult> Index()
        {
            // แก้ไข Query ให้แสดงเฉพาะค่าปรับที่ "ยังไม่ถูกชำระ" (PaidDate เป็น null)
            var unpaidFines = _context.Fines
                .Include(f => f.Loan)
                .ThenInclude(l => l.Member)
                .Include(f => f.Loan)
                .ThenInclude(l => l.Book)
                .Where(f => f.PaidDate == null) // <-- เพิ่มเงื่อนไขนี้เข้ามา
                .OrderByDescending(f => f.FineId);

            return View(await unpaidFines.ToListAsync());
        }

        // --- ***เพิ่มเมธอดใหม่นี้เข้ามาทั้งหมด*** ---
        // POST: Fines/MarkAsPaid/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(int id)
        {
            var fine = await _context.Fines.FindAsync(id);
            if (fine != null)
            {
                // ตั้งค่าวันที่ชำระเป็นวันปัจจุบัน
                fine.PaidDate = DateOnly.FromDateTime(DateTime.Today);
                _context.Update(fine);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        // --- จบส่วนที่เพิ่ม ---
    }
}