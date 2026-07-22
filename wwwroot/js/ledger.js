let page = 1;
const pageSize = 25;
let lastTotal = 0;

document.addEventListener('DOMContentLoaded', async () => {
  const products = await API.get('/products?activeOnly=false');
  document.getElementById('lProduct').innerHTML += products.map(p => `<option value="${p.id}">${p.name} (${p.sku})</option>`).join('');
  await loadLedger();
});

const typeBadge = (type) => {
  const map = { In: 'ok', Out: 'danger', AdjustmentIn: 'ok', AdjustmentOut: 'warn' };
  const label = { In: 'Stock In', Out: 'Stock Out', AdjustmentIn: 'Adjust +', AdjustmentOut: 'Adjust -' };
  return `<span class="badge-soft ${map[type] || 'muted'}">${label[type] || type}</span>`;
};

async function loadLedger() {
  try {
    const qs = new URLSearchParams({ page, pageSize });
    const productId = document.getElementById('lProduct').value;
    const from = document.getElementById('lFrom').value;
    const to = document.getElementById('lTo').value;
    if (productId) qs.set('productId', productId);
    if (from) qs.set('from', from);
    if (to) qs.set('to', to);

    const res = await API.get('/stock/ledger?' + qs.toString());
    lastTotal = res.total;
    const body = document.getElementById('ledgerBody');
    body.innerHTML = '';
    document.getElementById('ledgerEmpty').style.display = res.items.length === 0 ? 'block' : 'none';

    res.items.forEach(t => {
      body.innerHTML += `
        <tr>
          <td>${fmtDateTime(t.createdAt)}</td>
          <td><b>${t.productName}</b><div class="text-muted-custom" style="font-size:.75rem">${t.productSKU}</div></td>
          <td>${typeBadge(t.type)}</td>
          <td>${t.qty}</td>
          <td>${t.balanceAfter}</td>
          <td>${t.refNo || t.refType}</td>
          <td class="text-muted-custom">${t.notes || ''}</td>
        </tr>`;
    });

    document.getElementById('ledgerCount').textContent = `Showing page ${page} — ${res.total} total movements`;
  } catch (err) {
    toastError(err);
  }
}

function nextPage() { if (page * pageSize < lastTotal) { page++; loadLedger(); } }
function prevPage() { if (page > 1) { page--; loadLedger(); } }
