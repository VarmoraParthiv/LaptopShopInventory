// ---------- API helpers ----------
const API = {
  base: '/api',
  async _handle(res) {
    if (res.status === 204) return null;
    const data = await res.json().catch(() => null);
    if (!res.ok) {
      const msg = (data && data.message) ? data.message : `Request failed (${res.status})`;
      throw new Error(msg);
    }
    return data;
  },
  get(path) { return fetch(`${this.base}${path}`).then(r => this._handle(r)); },
  post(path, body) {
    return fetch(`${this.base}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    }).then(r => this._handle(r));
  },
  put(path, body) {
    return fetch(`${this.base}${path}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    }).then(r => this._handle(r));
  },
  del(path) {
    return fetch(`${this.base}${path}`, { method: 'DELETE' }).then(r => this._handle(r));
  }
};

// ---------- Toast ----------
function toast(message, type = 'info') {
  let host = document.getElementById('toastHost');
  if (!host) {
    host = document.createElement('div');
    host.id = 'toastHost';
    document.body.appendChild(host);
  }
  const el = document.createElement('div');
  el.className = `toast-msg ${type}`;
  el.textContent = message;
  host.appendChild(el);
  setTimeout(() => el.remove(), 3500);
}

function toastError(err) { toast(err.message || String(err), 'error'); }

// ---------- Formatters ----------
function money(n) {
  const v = Number(n || 0);
  return '₹' + v.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}
function fmtDate(d) {
  const dt = new Date(d);
  return dt.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
}
function fmtDateTime(d) {
  const dt = new Date(d);
  return dt.toLocaleString('en-IN', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
}
function todayISO() { return new Date().toISOString().slice(0, 10); }

// ---------- Sidebar ----------
const NAV_ITEMS = [
  { key: 'dashboard', href: 'index.html', icon: '&#9635;', label: 'Dashboard' },
  { key: 'products', href: 'products.html', icon: '&#128187;', label: 'Products' },
  { key: 'purchases', href: 'purchases.html', icon: '&#128230;', label: 'Purchases (Stock In)' },
  { key: 'sales', href: 'sales.html', icon: '&#128176;', label: 'Sales (Billing)' },
  { key: 'ledger', href: 'stock-ledger.html', icon: '&#128203;', label: 'Stock Ledger' },
  { key: 'reports', href: 'reports.html', icon: '&#128200;', label: 'Reports' },
  { key: 'master', href: 'master-data.html', icon: '&#9881;', label: 'Suppliers / Customers' }
];

function renderSidebar(activeKey) {
  const host = document.getElementById('sidebarHost');
  if (!host) return;
  const links = NAV_ITEMS.map(item => `
    <a href="${item.href}" class="${item.key === activeKey ? 'active' : ''}">
      <span>${item.icon}</span><span>${item.label}</span>
    </a>`).join('');

  host.innerHTML = `
    <aside class="sidebar">
      <div class="logo"><span class="dot"></span> Bhagawat Infotech</div>
      <nav>${links}</nav>
      <div class="section-label">System</div>
      <nav><a href="/swagger" target="_blank"><span>&#128268;</span><span>API Docs</span></a></nav>
    </aside>`;
}

document.addEventListener('DOMContentLoaded', () => {
  const active = document.body.getAttribute('data-page');
  if (active) renderSidebar(active);
});
