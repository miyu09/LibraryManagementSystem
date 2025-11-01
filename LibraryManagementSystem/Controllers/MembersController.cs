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
    public class MembersController : Controller
    {
        private readonly LibraryDbContext _context;

        public MembersController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: Members
        public async Task<IActionResult> Index()
        {
            var members = await _context.Members
                                        .OrderByDescending(m => m.MemberId)
                                        .ToListAsync();
            return View(members);
        }

        // GET: Members/History/5
        public async Task<IActionResult> History(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // 1. ค้นหาข้อมูลสมาชิก
            var member = await _context.Members.FindAsync(id);
            if (member == null)
            {
                return NotFound();
            }
            ViewBag.MemberName = member.FirstName + " " + member.LastName;

            // 2. ค้นหาประวัติการยืมทั้งหมดของสมาชิกคนนี้
            var loanHistory = await _context.Loans
                .Include(l => l.Book) // ดึงข้อมูลหนังสือมาด้วย
                .Where(l => l.MemberId == id)
                .OrderByDescending(l => l.LoanDate) // เรียงตามวันที่ยืมล่าสุด
                .ToListAsync();

            return View(loanHistory);
        }
        // GET: Members/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberId == id);
            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }

        // GET: Members/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Members/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MemberId,FirstName,LastName,Email,PhoneNumber,RegistrationDate")] Member member)
        {
            if (ModelState.IsValid)
            {
                _context.Add(member);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(member);
        }

        // GET: Members/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members.FindAsync(id);
            if (member == null)
            {
                return NotFound();
            }
            return View(member);
        }

        // POST: Members/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MemberId,FirstName,LastName,Email,PhoneNumber,RegistrationDate")] Member member)
        {
            if (id != member.MemberId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(member);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MemberExists(member.MemberId))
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
            return View(member);
        }

        // GET: Members/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberId == id);
            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }

        // POST: Members/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);
            if (member != null)
            {
                // --- ส่วนที่เพิ่มเข้ามาเพื่อแก้ปัญหา ---
                // 1. ค้นหาและลบประวัติการจอง (Reservations) ทั้งหมดของสมาชิกคนนี้
                var relatedReservations = _context.Reservations.Where(r => r.MemberId == id);
                if (relatedReservations.Any())
                {
                    _context.Reservations.RemoveRange(relatedReservations);
                }

                // 2. ค้นหาประวัติการยืม (Loans) ทั้งหมดของสมาชิกคนนี้
                var relatedLoans = _context.Loans.Where(l => l.MemberId == id);
                if (relatedLoans.Any())
                {
                    // 3. ก่อนจะลบการยืม ให้ไปค้นหาค่าปรับ (Fines) ที่เกี่ยวข้องกับการยืมเหล่านั้น แล้วลบทิ้งก่อน
                    //    3.1 สร้าง "รายการ" ของ LoanId ขึ้นมาก่อน
                    var loanIds = relatedLoans.Select(l => l.LoanId).ToList();
                    //    3.2 นำ "รายการ" นั้นไปใช้ค้นหา Fines ที่เกี่ยวข้อง
                    var relatedFines = _context.Fines.Where(f => f.LoanId.HasValue && loanIds.Contains(f.LoanId.Value));

                    if (relatedFines.Any())
                    {
                        _context.Fines.RemoveRange(relatedFines);
                    }

                    // 4. จากนั้นค่อยลบประวัติการยืมทั้งหมด
                    _context.Loans.RemoveRange(relatedLoans);
                }
                // --- จบส่วนที่เพิ่ม ---

                // 5. เมื่อข้อมูลที่เกี่ยวข้องถูกลบหมดแล้ว จึงค่อยลบสมาชิก
                _context.Members.Remove(member);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MemberExists(int id)
        {
            return _context.Members.Any(e => e.MemberId == id);
        }
    }
}
