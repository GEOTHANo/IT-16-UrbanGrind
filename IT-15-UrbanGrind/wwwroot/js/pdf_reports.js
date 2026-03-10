/**
 * Print & Export Reports
 * IT-15 UrbanGrind System
 */

let activeReportType = "";

/**
 * Shows the date range modal and sets the current report type
 * @param {string} type - The key from TEMPLATE_IDS
 */
function showDateRangeModal(type) {
    activeReportType = type;
    const modal = document.getElementById('reportDateModal');
    if (modal) {
        // Reset to "This Month" as default instead of custom
        document.getElementById('reportPeriodDropdown').value = "month";
        handlePeriodChange("month");

        modal.classList.remove('hidden');
        modal.classList.add('flex');
        document.body.classList.add('modal-open-blur');
    }
}

/**
 * Handles quick period selection logic
 * @param {string} period - today, week, month, year, custom
 */
function handlePeriodChange(period) {
    const startInput = document.getElementById('reportStartDate');
    const endInput = document.getElementById('reportEndDate');
    const customInputs = document.getElementById('customDateInputs');

    const today = new Date();
    let start = new Date();
    let end = new Date();

    switch (period) {
        case "today":
            start = today;
            end = today;
            customInputs.style.opacity = "0.5";
            customInputs.style.pointerEvents = "none";
            break;
        case "week":
            // Get Monday of current week
            const day = today.getDay();
            const diff = today.getDate() - day + (day === 0 ? -6 : 1);
            start = new Date(today.setDate(diff));
            end = new Date();
            customInputs.style.opacity = "0.5";
            customInputs.style.pointerEvents = "none";
            break;
        case "month":
            start = new Date(today.getFullYear(), today.getMonth(), 1);
            end = new Date();
            customInputs.style.opacity = "0.5";
            customInputs.style.pointerEvents = "none";
            break;
        case "year":
            start = new Date(today.getFullYear(), 0, 1);
            end = new Date();
            customInputs.style.opacity = "0.5";
            customInputs.style.pointerEvents = "none";
            break;
        case "custom":
            customInputs.style.opacity = "1";
            customInputs.style.pointerEvents = "auto";
            return; // Don't change values
    }

    startInput.valueAsDate = start;
    endInput.valueAsDate = end;
}

/**
 * Closes the report modal
 */
function closeReportModal() {
    const modal = document.getElementById('reportDateModal');
    if (modal) {
        modal.classList.add('hidden');
        modal.classList.remove('flex');
        document.body.classList.remove('modal-open-blur');
    }
}

/**
 * Triggers the PDF generation process using selected dates
 * Calls the backend to fetch data and generate PDF via PDFMonkey
 */
async function generateReportWithDates() {
    const start = document.getElementById('reportStartDate').value;
    const end = document.getElementById('reportEndDate').value;
    const btn = document.getElementById('generateReportBtn');

    if (!activeReportType) return;
    if (!start || !end) {
        alert("Please select both start and end dates.");
        return;
    }

    try {
        // UI Feedback
        const originalText = btn.innerHTML;
        btn.disabled = true;
        btn.innerHTML = '<i class="bi bi-hourglass-split animate-spin mr-2"></i> Generating PDF...';

        // 1. Call Backend to generate report
        const response = await fetch(`/Reports/GenerateReport?type=${activeReportType}&startDate=${start}&endDate=${end}`);

        if (!response.ok) {
            const errorText = await response.text();
            throw new Error(errorText || "Failed to generate report");
        }

        const result = await response.json();

        // 2. Open the Printable URL
        if (result.print_url) {
            window.open(result.print_url, '_blank');
            closeReportModal();
        } else if (result.download_url) {
            window.open(result.download_url, '_blank');
            closeReportModal();
        } else {
            throw new Error("Report source not found in response");
        }

    } catch (error) {
        console.error("Report Generation Error:", error);
        alert("System Error: " + error.message);
    } finally {
        btn.disabled = false;
        btn.innerHTML = '<i class="bi bi-file-pdf-fill mr-2"></i> Sync & Download PDF';
    }
}

/**
 * Specialized version for reports without date range (direct generation)
 */
async function generateDirectReport(type) {
    activeReportType = type;
    await generateReportWithDates();
}
