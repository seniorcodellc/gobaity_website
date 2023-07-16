using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using YallaBaity.Models;

namespace YallaBaity.Areas.DashBoard.Controllers
{
    [Area("DashBoard")]
    public class DriverAdminController : Controller
    {
        private readonly YallaBaityDBContext _context;

        public DriverAdminController(YallaBaityDBContext context)
        {
            _context = context;
        }

        // GET: DashBoard/DriverAdmin
        public async Task<IActionResult> Index()
        {
            return View(await _context.Drivers1.ToListAsync());
        }

        // GET: DashBoard/DriverAdmin/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var driver1 = await _context.Drivers1
                .FirstOrDefaultAsync(m => m.DriverId == id);
            if (driver1 == null)
            {
                return NotFound();
            }

            return View(driver1);
        }

        // GET: DashBoard/DriverAdmin/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: DashBoard/DriverAdmin/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("DriverId,DriverName,Phone,Password,NationalIdcardFace,NationalIdcardBack,HealthCertificateFace,HealthCertificateBack,DrivingLicenseFace,DrivingLicenseBack,PersonalLicenseFace,PersonalLicenseBack,IsDelete,IsApproved,IsActive")] Driver1 driver1)
        {
            if (ModelState.IsValid)
            {
                _context.Add(driver1);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(driver1);
        }

        // GET: DashBoard/DriverAdmin/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var driver1 = await _context.Drivers1.FindAsync(id);
            if (driver1 == null)
            {
                return NotFound();
            }
            return View(driver1);
        }

        // POST: DashBoard/DriverAdmin/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("DriverId,DriverName,Phone,Password,NationalIdcardFace,NationalIdcardBack,HealthCertificateFace,HealthCertificateBack,DrivingLicenseFace,DrivingLicenseBack,PersonalLicenseFace,PersonalLicenseBack,IsDelete,IsApproved,IsActive")] Driver1 driver1)
        {
            if (id != driver1.DriverId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(driver1);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!Driver1Exists(driver1.DriverId))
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
            return View(driver1);
        }

        // GET: DashBoard/DriverAdmin/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var driver1 = await _context.Drivers1
                .FirstOrDefaultAsync(m => m.DriverId == id);
            if (driver1 == null)
            {
                return NotFound();
            }

            return View(driver1);
        }

        // POST: DashBoard/DriverAdmin/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var driver1 = await _context.Drivers1.FindAsync(id);
            _context.Drivers1.Remove(driver1);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool Driver1Exists(int id)
        {
            return _context.Drivers1.Any(e => e.DriverId == id);
        }
    }
}
