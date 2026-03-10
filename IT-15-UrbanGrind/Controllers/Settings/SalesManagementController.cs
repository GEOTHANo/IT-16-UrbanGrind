using System;
using System.Linq;
using System.Collections.Generic;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers.Settings
{
    [Authorize]
    [Route("Settings/[action]")]
    public class SalesManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SalesManagementController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToAction("Login", "Account");
            }

            if (allowedRoles.Length == 0)
            {
                return null;
            }

            if (role != null && role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (role != null && allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            if (role != null && role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult SalesManagement(string? searchTerm, DateTime? startDate, DateTime? endDate)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            var query = _context.Sales.Include(s => s.Branch).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(s => s.IncomeDetails != null && s.IncomeDetails.Contains(searchTerm));
            }

            if (startDate.HasValue)
            {
                query = query.Where(s => s.IncomeStart >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(s => s.IncomeEnd <= endDate.Value);
            }

            var sales = query.OrderByDescending(s => s.CreatedAt).ToList();

            // Statistics for Cards
            var now = DateTime.Now;
            ViewBag.TotalSalesYear = _context.Sales
                .Where(s => s.IsActive == true && s.CreatedAt.Year == now.Year)
                .Sum(s => (decimal?)s.IncomeAmount) ?? 0;

            ViewBag.TotalSalesMonth = _context.Sales
                .Where(s => s.IsActive == true && s.CreatedAt.Year == now.Year && s.CreatedAt.Month == now.Month)
                .Sum(s => (decimal?)s.IncomeAmount) ?? 0;

            ViewBag.PayrollReductions = _context.Payrolls
                .Sum(p => (decimal?)p.TotalPayment) ?? 0;

            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").OrderBy(b => b.BranchName).ToList();
            ViewBag.Taxes = _context.Taxes.OrderByDescending(t => t.CreatedAt).ToList();

            return View("~/Views/Settings/SalesManagement.cshtml", sales);
        }

        [HttpPost]
        public IActionResult CreateSale(Sales sale)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                _context.Sales.Add(sale);
                _context.SaveChanges();
                TempData["Success"] = "Sale record added successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpGet]
        public IActionResult GetSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return Unauthorized();

            var sale = _context.Sales.Find(id);
            if (sale == null) return NotFound();

            return Json(sale);
        }

        [HttpPost]
        public IActionResult UpdateSale(Sales sale)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                var existingSale = _context.Sales.Find(sale.SalesID);
                if (existingSale != null)
                {
                    existingSale.IncomeDetails = sale.IncomeDetails;
                    existingSale.IncomeAmount = sale.IncomeAmount;
                    existingSale.IncomeStart = sale.IncomeStart;
                    existingSale.IncomeEnd = sale.IncomeEnd;
                    existingSale.BranchID = sale.BranchID;
                    existingSale.UpdatedAt = DateTime.Now;

                    _context.Sales.Update(existingSale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record updated successfully!";
                }
                else
                {
                    TempData["Error"] = "Sale record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult ArchiveSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var sale = _context.Sales.Find(id);
                if (sale != null)
                {
                    sale.IsActive = false;
                    sale.UpdatedAt = DateTime.Now;
                    _context.Sales.Update(sale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record archived successfully!";
                }
                else
                {
                    TempData["Error"] = "Sale record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error archiving sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult RestoreSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var sale = _context.Sales.Find(id);
                if (sale != null)
                {
                    sale.IsActive = true;
                    sale.UpdatedAt = DateTime.Now;
                    _context.Sales.Update(sale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record restored successfully!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error restoring sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult CreateTax(Tax tax)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(tax.TaxName) || tax.TaxPercentage < 0)
            {
                TempData["Error"] = "Tax name is required and percentage cannot be negative.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                _context.Taxes.Add(tax);
                _context.SaveChanges();
                TempData["Success"] = "Tax added successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpGet]
        public IActionResult GetTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return Unauthorized();

            var tax = _context.Taxes.Find(id);
            if (tax == null) return NotFound();

            return Json(tax);
        }

        [HttpPost]
        public IActionResult UpdateTax(Tax tax)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(tax.TaxName) || tax.TaxPercentage < 0)
            {
                TempData["Error"] = "Tax name is required and percentage cannot be negative.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                var existingTax = _context.Taxes.Find(tax.TaxID);
                if (existingTax != null)
                {
                    existingTax.TaxName = tax.TaxName;
                    existingTax.TaxPercentage = tax.TaxPercentage;
                    existingTax.TaxDescription = tax.TaxDescription;
                    existingTax.UpdatedAt = DateTime.Now;

                    _context.Taxes.Update(existingTax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax updated successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult ArchiveTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var tax = _context.Taxes.Find(id);
                if (tax != null)
                {
                    tax.IsActive = false;
                    tax.UpdatedAt = DateTime.Now;
                    _context.Taxes.Update(tax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax archived successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error archiving tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult RestoreTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var tax = _context.Taxes.Find(id);
                if (tax != null)
                {
                    tax.IsActive = true;
                    tax.UpdatedAt = DateTime.Now;
                    _context.Taxes.Update(tax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax restored successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error restoring tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }
    }
}
