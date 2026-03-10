/**
 * Urban Grind - Dedicated Payroll Management Logic (Restricted Schema)
 */

document.addEventListener('DOMContentLoaded', () => {
    // Initialize any tooltips or popovers if needed
    console.log("Payroll Restricted Ledger Module Online");
});

function runFilters() {
    const status = document.getElementById('statusFilter').value;
    const range = document.getElementById('dateRangeFilter').value;
    const search = document.getElementById('payrollSearch').value;

    window.location.href = `/Payroll/Index?status=${status}&dateRange=${range}&search=${search}`;
}

async function showDetails(id) {
    const modal = document.getElementById('payrollModal');
    const modalContent = document.getElementById('payrollModalContent');

    // Show loading state
    modalContent.innerHTML = `
        <div class="p-12 text-center">
            <div class="spinner-border text-[#3D4637] mb-4" role="status"></div>
            <p class="text-gray-400 text-xs font-bold uppercase tracking-widest">Accessing Ledger Core...</p>
        </div>
    `;

    modal.classList.remove('hidden');
    modal.classList.add('flex');
    setTimeout(() => {
        modalContent.classList.remove('scale-95', 'opacity-0');
        modalContent.classList.add('scale-100', 'opacity-100');
    }, 10);

    try {
        const response = await fetch(`/Payroll/GetPayrollDetails?id=${id}`);
        const html = await response.text();
        modalContent.innerHTML = html;
    } catch (error) {
        console.error("Ledger Retrieval Error", error);
        modalContent.innerHTML = `<div class="p-12 text-center text-red-600 font-bold">Connection Error. Please refresh.</div>`;
    }
}

function closeDetailsModal() {
    const modal = document.getElementById('payrollModal');
    const modalContent = document.getElementById('payrollModalContent');
    modalContent.classList.add('scale-95', 'opacity-0');
    modalContent.classList.remove('scale-100', 'opacity-100');
    setTimeout(() => {
        modal.classList.add('hidden');
        modal.classList.remove('flex');
    }, 300);
}

let currentRemitId = null;

async function confirmRemittance(id, name, amount, period) {
    currentRemitId = id;

    // Set text fields in the confirmation modal
    document.getElementById('confirm_EmployeeName').textContent = name;
    document.getElementById('confirm_Amount').textContent = `₱${amount}`;
    document.getElementById('confirm_Period').textContent = period;

    // Correctly show the custom CSS-only modal (not a BS5 modal)
    const modal = document.getElementById('confirmPaymentModal');
    const content = document.getElementById('confirmModalContent');

    modal.classList.remove('hidden');
    modal.classList.add('flex');
    setTimeout(() => {
        content.classList.remove('scale-95', 'opacity-0');
        content.classList.add('scale-100', 'opacity-100');
    }, 10);

    // Wire up the final button once
    document.getElementById('finalConfirmBtn').onclick = submitPayment;
}

function closeConfirmModal() {
    const modal = document.getElementById('confirmPaymentModal');
    const content = document.getElementById('confirmModalContent');
    content.classList.add('scale-95', 'opacity-0');
    content.classList.remove('scale-100', 'opacity-100');
    setTimeout(() => {
        modal.classList.add('hidden');
        modal.classList.remove('flex');
    }, 300);
}

async function submitPayment() {
    if (!currentRemitId) return;

    try {
        const response = await fetch('/Payroll/ConfirmPayment', {
            method: 'POST',
            body: new URLSearchParams({ payrollId: currentRemitId }),
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' }
        });

        const result = await response.json();

        if (result.success) {
            // Success alert could also be a modal, but for now we follow request - markings
            closeConfirmModal();
            location.reload();
        } else {
            alert(result.message || "Remittance Failed");
            closeConfirmModal();
        }
    } catch (error) {
        console.error("Sync Error", error);
        alert("Network Communication Link Disrupted");
        closeConfirmModal();
    }
}
