using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(ApplicationDbContext context)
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

            if (role == "SuperAdmin")
            {
                return null;
            }

            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            if (role == "Employee")
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult Supplier(string? searchTerm, string? statusFilter)
        {

            var check = CheckAccess("Admin");
            if (check != null) return check;

            var query = _context.Suppliers.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(s => s.FirstName.Contains(searchTerm) || 
                                       s.LastName.Contains(searchTerm) || 
                                       s.Email.Contains(searchTerm) ||
                                       s.PrimaryProducts.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "All Statuses")
            {
                query = query.Where(s => s.Status == statusFilter);
            }

            var suppliers = query.OrderByDescending(s => s.SupplierID).ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.TotalSuppliers = _context.Suppliers.Count();
            ViewBag.ActiveSuppliers = _context.Suppliers.Count(s => s.Status == "Active");
            ViewBag.Suppliers = _context.Suppliers.Where(s => s.Status == "Active").ToList();

            return View(suppliers);
        }

        [HttpGet]
        public IActionResult GetSupplier(int id)
        {
            var supplier = _context.Suppliers.Find(id);
            if (supplier == null)
            {
                return NotFound();
            }
            return Json(supplier);
        }

        [HttpPost]
        public IActionResult CreateSupplier(Supplier supplier)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            if (ModelState.IsValid)
            {
                supplier.CreatedAt = DateTime.Now;
                supplier.UpdatedAt = DateTime.Now;
                supplier.Status = "Active";
                _context.Suppliers.Add(supplier);
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Add Supplier",
                        Details = $"Added new supplier: {supplier.FirstName} {supplier.LastName}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Supplier added successfully!";
            }
            else
            {
                var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to add supplier. " + errors;
            }

            return RedirectToAction("Supplier");
        }

        [HttpPost]
        public IActionResult UpdateSupplier(Supplier supplier)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var existingSupplier = _context.Suppliers.Find(supplier.SupplierID);
            if (existingSupplier == null)
            {
                TempData["Error"] = "Supplier not found.";
                return RedirectToAction("Supplier");
            }

            existingSupplier.FirstName = supplier.FirstName;
            existingSupplier.LastName = supplier.LastName;
            existingSupplier.MiddleName = supplier.MiddleName;
            existingSupplier.Email = supplier.Email;
            existingSupplier.ContactNumber = supplier.ContactNumber;
            existingSupplier.Address = supplier.Address;
            existingSupplier.PrimaryProducts = supplier.PrimaryProducts;
            existingSupplier.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Update Supplier",
                    Details = $"Updated supplier ID: {existingSupplier.SupplierID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Supplier updated successfully!";

            return RedirectToAction("Supplier");
        }

        [HttpPost]
        public IActionResult ArchiveSupplier(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var supplier = _context.Suppliers.Find(id);
            if (supplier == null)
            {
                TempData["Error"] = "Supplier not found.";
                return RedirectToAction("Supplier");
            }

            supplier.Status = "Inactive";
            supplier.UpdatedAt = DateTime.Now;
            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Archive Supplier",
                    Details = $"Archived supplier ID: {supplier.SupplierID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Supplier archived successfully!";

            return RedirectToAction("Supplier");
        }

        [HttpPost]
        public IActionResult RestoreSupplier(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var supplier = _context.Suppliers.Find(id);
            if (supplier == null)
            {
                TempData["Error"] = "Supplier not found.";
                return RedirectToAction("Supplier");
            }

            supplier.Status = "Active";
            supplier.UpdatedAt = DateTime.Now;
            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Restore Supplier",
                    Details = $"Restored supplier ID: {supplier.SupplierID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Supplier restored successfully!";

            return RedirectToAction("Supplier");
        }

        public IActionResult InventoryItems(string? searchTerm, string? categoryFilter, string? statusFilter)
        {

            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var query = _context.Items.Include(i => i.Supplier).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(i => i.ItemName.Contains(searchTerm) || i.Description.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(categoryFilter) && categoryFilter != "All Categories")
            {
                query = query.Where(i => i.Category == categoryFilter);
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "Status: All")
            {
                if (statusFilter == "Active") query = query.Where(i => i.Status == "Active");
                else if (statusFilter == "Inactive") query = query.Where(i => i.Status == "Inactive");
            }

            var items = query.OrderByDescending(i => i.ItemID).ToList();

            foreach (var item in items)
            {
                var latestStock = _context.InventoryQuantities
                    .Where(q => q.ItemID == item.ItemID)
                    .OrderByDescending(q => q.QuantityID)
                    .FirstOrDefault();

                item.InitialQuantity = (decimal)(latestStock?.Quantity ?? 0);
            }

            ViewBag.SearchTerm = searchTerm;
            ViewBag.CategoryFilter = categoryFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.Suppliers = _context.Suppliers.Where(s => s.Status == "Active").ToList();
            ViewBag.AllItems = _context.Items.Where(i => i.Status == "Active").ToList();
            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").ToList();

            return View(items);
        }

        [HttpGet]
        public IActionResult GetItem(int id)
        {
            var item = _context.Items.Find(id);
            if (item == null) return NotFound();
            return Json(item);
        }

        [HttpPost]
        public IActionResult CreateItem(Items item)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            if (ModelState.IsValid)
            {
                item.CreatedAt = DateTime.Now;
                item.UpdatedAt = DateTime.Now;
                item.Status = "Active";
                item.ItemAmount = item.UnitPrice * item.InitialQuantity;
                _context.Items.Add(item);
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Add Item",
                        Details = $"Added new item: {item.ItemName}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Item created successfully!";
            }
            else
            {
                var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to create item. " + errors;
            }

            return RedirectToAction("InventoryItems");
        }

        [HttpPost]
        public IActionResult UpdateItem(Items item)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var existingItem = _context.Items.Find(item.ItemID);
            if (existingItem == null)
            {
                TempData["Error"] = "Item not found.";
                return RedirectToAction("InventoryItems");
            }

            existingItem.ItemName = item.ItemName;
            existingItem.Description = item.Description;
            existingItem.Category = item.Category;
            existingItem.UnitMeasurement = item.UnitMeasurement;
            existingItem.UnitPrice = item.UnitPrice;
            existingItem.SupplierID = item.SupplierID;
            existingItem.ReorderLevel = item.ReorderLevel;
            existingItem.MinStock = item.MinStock;
            existingItem.InitialQuantity = item.InitialQuantity;
            existingItem.ItemAmount = item.UnitPrice * item.InitialQuantity;
            existingItem.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Update Item",
                    Details = $"Updated item: {existingItem.ItemName}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Item updated successfully!";

            return RedirectToAction("InventoryItems");
        }

        [HttpPost]
        public IActionResult ArchiveItem(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var item = _context.Items.Find(id);
            if (item == null)
            {
                TempData["Error"] = "Item not found.";
                return RedirectToAction("InventoryItems");
            }

            item.Status = "Inactive";
            item.UpdatedAt = DateTime.Now;
            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Archive Item",
                    Details = $"Archived item ID: {item.ItemID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Item archived successfully!";

            return RedirectToAction("InventoryItems");
        }

        [HttpPost]
        public IActionResult RestoreItem(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var item = _context.Items.Find(id);
            if (item == null)
            {
                TempData["Error"] = "Item not found.";
                return RedirectToAction("InventoryItems");
            }

            item.Status = "Active";
            item.UpdatedAt = DateTime.Now;
            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Restore Item",
                    Details = $"Restored item ID: {item.ItemID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Item restored successfully!";

            return RedirectToAction("InventoryItems");
        }
        [HttpPost]
        public IActionResult CreateStock(InventoryQuantity stock)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var employeeIdStr = HttpContext.Session.GetString("EmployeeID");
            if (string.IsNullOrEmpty(employeeIdStr))
            {
                TempData["Error"] = "Unable to identify current user. Please re-login.";
                return RedirectToAction("InventoryItems");
            }

            if (int.TryParse(employeeIdStr, out int employeeId))
            {
                stock.AddedBy = employeeId;
            }
            else
            {
                TempData["Error"] = "Invalid user ID session.";
                return RedirectToAction("InventoryItems");
            }

            if (ModelState.IsValid)
            {
                if (stock.Quantity <= 0)
                {
                    TempData["Error"] = "Quantity to add must be greater than zero. Negative numbers are not allowed.";
                    return RedirectToAction("InventoryItems");
                }

                var item = _context.Items.Find(stock.ItemID);
                if (item == null)
                {
                    TempData["Error"] = "Item not found.";
                    return RedirectToAction("InventoryItems");
                }

                decimal inputToAdd = (decimal)stock.Quantity;
                decimal newTotal = item.InitialQuantity + inputToAdd;

                stock.Quantity = (int)newTotal; 
                stock.CreatedAt = DateTime.Now;
                stock.Status = "Available";
                
                _context.InventoryQuantities.Add(stock);

                item.InitialQuantity = newTotal;
                item.ItemAmount = item.UnitPrice * item.InitialQuantity;
                item.UpdatedAt = DateTime.Now;

                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Add Stock",
                        Details = $"Added stock for item ID {item.ItemID}, Quantity added: {inputToAdd}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Stock added successfully!";
            }
            else
            {
                var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to add stock. " + errors;
            }

            return RedirectToAction("InventoryItems");
        }

        [HttpPost]
        public IActionResult AdjustStock(int ItemID, int BranchID, decimal AdjustmentQuantity, string? Invoice)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var employeeIdStr = HttpContext.Session.GetString("EmployeeID");
            if (string.IsNullOrEmpty(employeeIdStr) || !int.TryParse(employeeIdStr, out int employeeId))
            {
                TempData["Error"] = "Session expired or invalid user ID.";
                return RedirectToAction("InventoryItems");
            }

            if (AdjustmentQuantity <= 0)
            {
                TempData["Error"] = "Deduction amount must be a positive number. Negative values or zero are not allowed.";
                return RedirectToAction("InventoryItems");
            }

            var item = _context.Items.Find(ItemID);
            if (item == null)
            {
                TempData["Error"] = "Item not found.";
                return RedirectToAction("InventoryItems");
            }

            if (item.InitialQuantity < AdjustmentQuantity)
            {
                TempData["Error"] = $"Error: User input ({AdjustmentQuantity}) is greater than current stock balance ({item.InitialQuantity}). Deduction failed.";
                return RedirectToAction("InventoryItems");
            }

            decimal newTotal = item.InitialQuantity - AdjustmentQuantity;

            var stockAdjustment = new InventoryQuantity
            {
                ItemID = ItemID,
                BranchID = BranchID,
                AddedBy = employeeId,
                Quantity = (int)newTotal, // STORE THE RESULT (600) instead of deduction (-400)
                Invoice = Invoice ?? "ADJUSTMENT",
                CreatedAt = DateTime.Now,
                Status = "Adjusted"
            };

            _context.InventoryQuantities.Add(stockAdjustment);

            item.InitialQuantity = newTotal;
            item.ItemAmount = item.UnitPrice * item.InitialQuantity;
            item.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Adjust Stock",
                    Details = $"Adjusted stock for item ID {item.ItemID}, Deduction: {AdjustmentQuantity}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Inventory checked and updated successfully!";

            return RedirectToAction("InventoryItems");
        }
    }
}
