// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

/* Premium Client Side Paginator */
function initPagination() {
    const itemsPerPage = 5;

    // Desktop Tables
    document.querySelectorAll('table').forEach(table => {
        if (table.closest('.modal') || window.location.pathname.includes('PrintReport') || table.classList.contains('no-pagination')) return;
        const tbody = table.querySelector('tbody');
        if (!tbody) return;

        const rows = Array.from(tbody.querySelectorAll('tr'));
        if (rows.length === 0 || (rows.length === 1 && rows[0].innerText.toLowerCase().includes('no '))) return;

        // The container that is hidden on mobile
        let wrapperElement = table.closest('.hidden.md\\:block') || table.closest('.overflow-x-auto') || table.parentElement;

        setupPaginationForElement(wrapperElement, rows, itemsPerPage, 'hidden md:flex');
    });

    // Mobile Containers
    document.querySelectorAll('.md\\:hidden > .space-y-4, .md\\:hidden.space-y-4').forEach(mobileContainer => {
        if (mobileContainer.closest('.modal') || window.location.pathname.includes('PrintReport') || mobileContainer.classList.contains('no-pagination')) return;

        const cards = Array.from(mobileContainer.children).filter(c => c.tagName === 'DIV' && !c.classList.contains('pagination-controls'));
        if (cards.length === 0 || (cards.length === 1 && cards[0].innerText.toLowerCase().includes('no '))) return;

        setupPaginationForElement(mobileContainer, cards, itemsPerPage, 'flex md:hidden');
    });
}

function setupPaginationForElement(wrapperElement, items, limit, visibilityClasses) {
    wrapperElement.paginatedItems = items;
    wrapperElement.currentPage = 1;
    wrapperElement.itemsPerPage = limit;

    if (!wrapperElement.id) {
        wrapperElement.id = 'pagination-wrapper-' + Math.random().toString(36).substr(2, 9);
    }

    const oldControls = wrapperElement.parentNode.querySelector('.pagination-controls-' + wrapperElement.id);
    if (oldControls) oldControls.remove();

    const controls = document.createElement('div');
    controls.className = `pagination-controls pagination-controls-${wrapperElement.id} ${visibilityClasses} flex-col sm:flex-row justify-between items-center px-6 py-4 bg-white border-t border-gray-100 rounded-b-xl`;
    controls.style.marginTop = '-2px'; // seamless connection
    controls.innerHTML = `
        <div class="text-xs font-semibold text-gray-400 uppercase tracking-widest mb-3 sm:mb-0 pagination-info"></div>
        <div class="flex items-center gap-1.5 isolate">
            <button class="btn-prev w-8 h-8 flex items-center justify-center rounded-lg border border-gray-200 text-gray-500 bg-white hover:bg-gray-50 hover:text-[#3D4637] transition-all disabled:opacity-40 disabled:cursor-not-allowed shadow-sm">
                <i class="bi bi-chevron-left text-[10px] font-bold"></i>
            </button>
            <div class="page-numbers flex items-center gap-1"></div>
            <button class="btn-next w-8 h-8 flex items-center justify-center rounded-lg border border-gray-200 text-gray-500 bg-white hover:bg-gray-50 hover:text-[#3D4637] transition-all disabled:opacity-40 disabled:cursor-not-allowed shadow-sm">
                <i class="bi bi-chevron-right text-[10px] font-bold"></i>
            </button>
        </div>
    `;

    wrapperElement.parentNode.insertBefore(controls, wrapperElement.nextSibling);

    const btnPrev = controls.querySelector('.btn-prev');
    const btnNext = controls.querySelector('.btn-next');

    btnPrev.addEventListener('click', () => {
        if (wrapperElement.currentPage > 1) {
            wrapperElement.currentPage--;
            renderPagination(wrapperElement, controls);
        }
    });

    btnNext.addEventListener('click', () => {
        const visibleItems = wrapperElement.paginatedItems.filter(i => !i.classList.contains('filtered-out'));
        const totalPages = Math.ceil(visibleItems.length / wrapperElement.itemsPerPage);
        if (wrapperElement.currentPage < totalPages) {
            wrapperElement.currentPage++;
            renderPagination(wrapperElement, controls);
        }
    });

    wrapperElement.paginationControls = controls;
    renderPagination(wrapperElement, controls);
}

function renderPagination(wrapperElement, controls) {
    const items = wrapperElement.paginatedItems;
    const activeItems = items.filter(i => !i.classList.contains('filtered-out'));
    const totalPages = Math.ceil(activeItems.length / wrapperElement.itemsPerPage) || 1;

    if (wrapperElement.currentPage > totalPages) wrapperElement.currentPage = totalPages;
    if (wrapperElement.currentPage < 1) wrapperElement.currentPage = 1;

    const startIdx = (wrapperElement.currentPage - 1) * wrapperElement.itemsPerPage;
    const endIdx = startIdx + wrapperElement.itemsPerPage;

    items.forEach(item => {
        item.style.display = 'none';
        item.classList.remove('pagination-visible');
    });

    const pageItems = activeItems.slice(startIdx, endIdx);
    pageItems.forEach(item => {
        item.style.display = '';
        item.classList.add('pagination-visible');
    });

    const info = controls.querySelector('.pagination-info');
    const btnPrev = controls.querySelector('.btn-prev');
    const btnNext = controls.querySelector('.btn-next');
    const pageNumbers = controls.querySelector('.page-numbers');

    if (info) {
        info.innerHTML = `Showing <span class="text-gray-800 font-bold">${activeItems.length === 0 ? 0 : startIdx + 1}</span> - <span class="text-gray-800 font-bold">${Math.min(endIdx, activeItems.length)}</span> of <span class="text-gray-800 font-bold">${activeItems.length}</span>`;
    }

    if (btnPrev) btnPrev.disabled = wrapperElement.currentPage <= 1;
    if (btnNext) btnNext.disabled = wrapperElement.currentPage >= totalPages;

    if (pageNumbers) {
        let html = '';
        const maxPagesToShow = 5;
        let startPage = Math.max(1, wrapperElement.currentPage - Math.floor(maxPagesToShow / 2));
        let endPage = Math.min(totalPages, startPage + maxPagesToShow - 1);

        if (endPage - startPage + 1 < maxPagesToShow) {
            startPage = Math.max(1, endPage - maxPagesToShow + 1);
        }

        if (startPage > 1) {
            html += `<button data-page="1" class="page-btn w-8 h-8 flex items-center justify-center rounded-lg border border-transparent text-gray-600 text-xs font-bold hover:bg-gray-100 transition-colors">1</button>`;
            if (startPage > 2) {
                html += `<span class="w-8 h-8 flex items-center justify-center text-gray-400 text-xs font-bold">...</span>`;
            }
        }

        for (let i = startPage; i <= endPage; i++) {
            if (i === wrapperElement.currentPage) {
                html += `<button aria-current="page" class="w-8 h-8 flex items-center justify-center rounded-lg bg-[#3D4637] text-white text-xs font-bold shadow-md transform scale-105 transition-all">${i}</button>`;
            } else {
                html += `<button data-page="${i}" class="page-btn w-8 h-8 flex items-center justify-center rounded-lg border border-transparent text-gray-600 text-xs font-bold hover:bg-gray-100 transition-colors">${i}</button>`;
            }
        }

        if (endPage < totalPages) {
            if (endPage < totalPages - 1) {
                html += `<span class="w-8 h-8 flex items-center justify-center text-gray-400 text-xs font-bold">...</span>`;
            }
            html += `<button data-page="${totalPages}" class="page-btn w-8 h-8 flex items-center justify-center rounded-lg border border-transparent text-gray-600 text-xs font-bold hover:bg-gray-100 transition-colors">${totalPages}</button>`;
        }

        pageNumbers.innerHTML = html;

        pageNumbers.querySelectorAll('.page-btn').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const page = parseInt(e.target.getAttribute('data-page'));
                wrapperElement.currentPage = page;
                renderPagination(wrapperElement, controls);
            });
        });
    }

    if (activeItems.length === 0 || activeItems.length <= wrapperElement.itemsPerPage) {
        // Option to hide pagination when only 1 page exist
        // For premium feel, keeping it visible but disabled looks nice, 
        // but hiding it is cleaner. Let's hide if only 1 page.
        if (activeItems.length === 0) {
            controls.style.display = 'none';
        } else {
            // we will keep it displayed to show "Showing x - y of z"
            controls.style.display = '';
        }
    } else {
        controls.style.display = '';
    }
}

window.updateAllPaginations = function () {
    document.querySelectorAll('[id^="pagination-wrapper-"]').forEach(wrapper => {
        if (wrapper.paginatedItems && wrapper.paginationControls) {
            wrapper.currentPage = 1;
            renderPagination(wrapper, wrapper.paginationControls);
        }
    });
};


window.toggleModal = function (modalId) {
    const modal = document.getElementById(modalId);
    if (!modal) return;

    const isOpening = modal.classList.contains('hidden');

    if (isOpening) {
        modal.classList.remove('hidden');
        document.body.classList.add('modal-open-blur');
        // Small delay to ensure display: flex is applied before opacity transitions if any
        setTimeout(() => {
            modal.style.opacity = '1';
        }, 10);
    } else {
        modal.classList.add('hidden');
        // Check if any other custom modals are still open
        const openModals = document.querySelectorAll('.fixed.inset-0:not(.hidden)');
        if (openModals.length === 0) {
            document.body.classList.remove('modal-open-blur');
        }
    }
};

if (document.readyState === 'loading') {
    document.addEventListener("DOMContentLoaded", initPagination);
} else {
    initPagination();
}
