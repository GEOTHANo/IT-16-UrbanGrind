/**
 * Urban Grind - Payroll Management System Logic
 */

const PayrollUI = {
    modal: null,
    toast: null,

    init: function () {
        this.modal = new bootstrap.Modal(document.getElementById('employeeDetailModal'));
        this.toast = new bootstrap.Toast(document.getElementById('payrollToast'));
        console.log("Payroll System Initialized");
    },

    showToast: function (message, type = 'success') {
        const toastEl = document.getElementById('payrollToast');
        const messageEl = document.getElementById('toastMessage');

        toastEl.className = `toast align-items-center text-white bg-${type} border-0 shadow-lg`;
        messageEl.textContent = message;

        this.toast.show();
    }
};

document.addEventListener('DOMContentLoaded', () => {
    PayrollUI.init();
});

function applyDateFilter(type) {
    const url = new URL(window.location.href);
    url.searchParams.set('filterType', type);
    url.searchParams.delete('startDate');
    url.searchParams.delete('endDate');
    window.location.href = url.toString();
}

function applyCustomRange() {
    const start = document.getElementById('startDate').value;
    const end = document.getElementById('endDate').value;

    if (!start || !end) {
        PayrollUI.showToast("Please select both start and end dates", "warning");
        return;
    }

    const url = new URL(window.location.href);
    url.searchParams.set('startDate', start);
    url.searchParams.set('endDate', end);
    url.searchParams.set('filterType', 'Custom');
    window.location.href = url.toString();
}

async function loadEmployeeCards() {
    const grid = document.getElementById('employeeCardsGrid');
    const search = document.getElementById('employeeSearch').value;
    const branch = document.getElementById('branchFilter').value;
    const pos = document.getElementById('positionFilter').value;
    const status = document.getElementById('statusFilter').value;
    const start = document.getElementById('startDate').value;
    const end = document.getElementById('endDate').value;

    // Show skeletons if implemented, or just fade
    grid.style.opacity = '0.5';

    try {
        const params = new URLSearchParams({
            start: start,
            end: end,
            branch: branch,
            position: pos,
            status: status,
            search: search
        });

        const response = await fetch(`/Payroll/GetFilteredEmployees?${params.toString()}`);
        const html = await response.text();

        grid.innerHTML = html;
        grid.style.opacity = '1';
    } catch (error) {
        console.error("Filtering failed", error);
        PayrollUI.showToast("Unable to refresh employee list", "danger");
    }
}

function clearFilters() {
    document.getElementById('employeeSearch').value = '';
    document.getElementById('branchFilter').selectedIndex = 0;
    document.getElementById('positionFilter').selectedIndex = 0;
    document.getElementById('statusFilter').selectedIndex = 0;
    loadEmployeeCards();
}

async function openEmployeeModal(id) {
    const container = document.getElementById('modalBodyContainer');
    const loader = document.getElementById('modalContentLoader');
    const start = document.getElementById('startDate').value;
    const end = document.getElementById('endDate').value;

    container.innerHTML = '';
    loader.classList.remove('d-none');
    PayrollUI.modal.show();

    try {
        const response = await fetch(`/Payroll/GetEmployeeDetails?id=${id}&start=${start}&end=${end}`);
        const html = await response.text();

        loader.classList.add('d-none');
        container.innerHTML = html;

        // Initialize any tooltips or tabs inside modal if needed
    } catch (error) {
        console.error("Modal loading failed", error);
        PayrollUI.modal.hide();
        PayrollUI.showToast("System failed to retrieve employee details", "danger");
    }
}

async function updatePayStatus(id, status) {
    if (status === 'Paid' && !confirm(`Mark this payroll as PAID? This will settle the records for this period.`)) {
        return;
    }

    const start = document.getElementById('startDate').value;
    const end = document.getElementById('endDate').value;

    try {
        const formData = new URLSearchParams();
        formData.append('employeeId', id);
        formData.append('periodStart', start);
        formData.append('periodEnd', end);
        formData.append('status', status);

        const response = await fetch('/Payroll/UpdatePayStatus', {
            method: 'POST',
            body: formData,
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded'
            }
        });

        const result = await response.json();

        if (result.success) {
            PayrollUI.showToast(result.message, "success");
            loadEmployeeCards(); // Refresh the grid

            // If modal is open, we could refresh it or close it
            const modalOpen = document.getElementById('employeeDetailModal').classList.contains('show');
            if (modalOpen) {
                // Optionally refresh modal content if we stay on Tab 3
                openEmployeeModal(id);
            }
        } else {
            PayrollUI.showToast(result.message || "Update failed", "danger");
        }
    } catch (error) {
        console.error("Status update disrupted", error);
        PayrollUI.showToast("Network disruption: Status not saved", "danger");
    }
}

function confirmUpdateStatus(id, status, netPay) {
    if (confirm(`CONFIRM PAYMENT\n\nAre you sure you want to mark this payroll as ${status.toUpperCase()}?\nNet Compensation: ₱${netPay}\n\nFinalize remittance now?`)) {
        updatePayStatus(id, status);
    }
}
