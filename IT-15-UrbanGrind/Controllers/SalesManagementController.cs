using System;
using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace IT_15_UrbanGrind.Controllers
{
    public class SalesManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SalesManagementController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check access based on roles
        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToAction("Login", "Account");
            }

            // If no specific roles are required, just being logged in is enough
            if (allowedRoles.Length == 0)
            {
                return null;
            }

            // SuperAdmin has access to everything
            if (role == "SuperAdmin")
            {
                return null;
            }

            // Check if user has one of the allowed roles
            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            // Access denied handling
            if (role == "Employee")
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult Index()
        {
            return RedirectToAction("SalesManagement", "Home");
        }

        [HttpPost]
        public IActionResult Create(Sales sale)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction(nameof(Index));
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

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult GetSale(int id)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return Unauthorized();

            var sale = _context.Sales.Find(id);
            if (sale == null) return NotFound();

            return Json(sale);
        }

        [HttpPost]
        public IActionResult Update(Sales sale)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction(nameof(Index));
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

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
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

            return RedirectToAction(nameof(Index));
        }
    }
}
