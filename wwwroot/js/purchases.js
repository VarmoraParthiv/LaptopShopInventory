let purchaseModal;
let viewPurchaseModal;
let allProducts = [];
let rowCounter = 0;
let editingPurchaseId = null;

document.addEventListener('DOMContentLoaded', async () => {
  purchaseModal = new bootstrap.Modal(document.getElementById('purchaseModal'));
  viewPurchaseModal = new bootstrap.Modal(document.getElementById('viewPurchaseModal'));
  await loadSuppliers();
  allProducts = await API.get('/products');
  await loadPurchases();
  document.getElementById('purchaseForm').addEventListener('submit', savePurchase);
});

async function loadSuppliers() {
  try {
    const suppliers = await API.get('/suppliers?activeOnly=true');
    const host = document.getElementById('pSupplier');
    // always include a placeholder option so browser shows hint and required works
    const opts = ['<option value="">Select supplier...</option>'];
    if (suppliers && suppliers.length) {
      opts.push(...suppliers.map(s => `<option value="${s.id}">${s.name}</option>`));
    }
    host.innerHTML = opts.join('');
  } catch (err) {
    toastError(err);
    // keep a placeholder so user sees control
    document.getElementById('pSupplier').innerHTML = '<option value="">Select supplier...</option>';
  }
}

async function loadPurchases() {
  try {
    const purchases = await API.get('/purchases');
    const body = document.getElementById('purchasesBody');
    body.innerHTML = '';
    document.getElementById('purchasesEmpty').style.display = purchases.length === 0 ? 'block' : 'none';
    purchases.forEach(p => {
      body.innerHTML += `
        <tr>
          <td><code>${p.purchaseNo}</code></td>
          <td>${p.supplierName}</td>
          <td>${fmtDate(p.purchaseDate)}</td>
          <td>${money(p.totalAmount)}</td>
          <td><span class="badge-soft ${p.paymentStatus === 0 ? 'ok' : 'warn'}">${['Paid','Partially Paid','Unpaid'][p.paymentStatus]}</span></td>
          <td class="text-end">
            <button class="btn btn-sm btn-outline-accent me-2" onclick="editPurchase(${p.id})">Edit</button>
            <button class="btn btn-sm btn-outline-secondary" onclick="viewPurchase(${p.id})">View</button>
          </td>
        </tr>
      `;
    });
  } catch (err) {
    toastError(err);
  }
}

function openPurchaseModal() {
  document.getElementById('purchaseForm').reset();
  document.getElementById('pDate').value = todayISO();
  document.getElementById('purchaseItemsBody').innerHTML = '';
  rowCounter = 0;
  editingPurchaseId = null;
  document.querySelector('#purchaseModal .modal-title').textContent = 'New Purchase (Stock In)';
  // ensure supplier placeholder present
  if (!document.getElementById('pSupplier').value) document.getElementById('pSupplier').value = '';
  addPurchaseRow();
}

async function editPurchase(id) {
  try {
    const p = await API.get(`/purchases/${id}`);

    // Set editing mode
    editingPurchaseId = id;

    // Pre-fill form
    document.getElementById('purchaseForm').reset();
    document.getElementById('pSupplier').value = p.supplierId;
    document.getElementById('pDate').value = p.purchaseDate.split('T')[0];
    document.getElementById('pNotes').value = p.notes || '';
    document.getElementById('pDiscount').value = p.discount || 0;

    // Clear and populate items
    document.getElementById('purchaseItemsBody').innerHTML = '';
    rowCounter = 0;

    p.items.forEach(item => {
      const id = rowCounter++;
      const options = allProducts.map(prod => {
        const selected = prod.id === item.productId ? 'selected' : '';
        return `<option value="${prod.id}" data-cost="${prod.purchasePrice}" ${selected}>${prod.name} (${prod.sku})</option>`;
      }).join('');

      const row = document.createElement('tr');
      row.id = `prow-${id}`;
      row.innerHTML = `
        <td>
          <select class="form-select form-select-sm" onchange="prefillCost(${id})"><option value="">Select product...</option>${options}</select>
        </td>
        <td><input type="number" min="1" value="${item.qty}" class="form-control form-control-sm" style="width:80px" oninput="recalcPurchaseTotals()"></td>
        <td><input type="number" min="0" step="0.01" value="${item.unitCost}" class="form-control form-control-sm" style="width:110px" oninput="recalcPurchaseTotals()"></td>
        <td class="line-total">${money(item.lineTotal)}</td>
        <td><button type="button" class="btn btn-sm btn-outline-danger" onclick="removePurchaseRow(${id})">✕</button></td>
      `;
      document.getElementById('purchaseItemsBody').appendChild(row);
    });

    // Update modal title
    document.querySelector('#purchaseModal .modal-title').textContent = `Edit Purchase ${p.purchaseNo}`;

    // Recalculate totals
    recalcPurchaseTotals();

    // Show modal
    purchaseModal.show();
  } catch (err) {
    toastError(err);
  }
}

function addPurchaseRow() {
  const id = rowCounter++;
  const options = allProducts && allProducts.length
    ? allProducts.map(p => `<option value="${p.id}" data-cost="${p.purchasePrice}">${p.name} (${p.sku})</option>`).join('')
    : '';
  const row = document.createElement('tr');
  row.id = `prow-${id}`;
  row.innerHTML = `
    <td>
      <select class="form-select form-select-sm" onchange="prefillCost(${id})"><option value="">Select product...</option>${options}</select>
    </td>
    <td><input type="number" min="1" value="1" class="form-control form-control-sm" style="width:80px" oninput="recalcPurchaseTotals()"></td>
    <td><input type="number" min="0" step="0.01" value="0" class="form-control form-control-sm" style="width:110px" oninput="recalcPurchaseTotals()"></td>
    <td class="line-total">₹0.00</td>
    <td><button type="button" class="btn btn-sm btn-outline-danger" onclick="removePurchaseRow(${id})">✕</button></td>
  `;
  document.getElementById('purchaseItemsBody').appendChild(row);
  prefillCost(id);
  return id;
}

function prefillCost(id) {
  const row = document.getElementById(`prow-${id}`);
  const select = row.querySelector('select');
  const costInput = row.querySelectorAll('input')[1];
  const selectedCost = select.selectedOptions[0]?.dataset.cost || 0;
  if (parseFloat(costInput.value) === 0) costInput.value = selectedCost;
  recalcPurchaseTotals();
}

function removePurchaseRow(id) {
  document.getElementById(`prow-${id}`)?.remove();
  recalcPurchaseTotals();
}

function getPurchaseTaxPercent(productId) {
  const p = allProducts.find(x => x.id === productId);
  return p ? p.taxPercent : 18;
}

function recalcPurchaseTotals() {
  let subTotal = 0, tax = 0;
  document.querySelectorAll('#purchaseItemsBody tr').forEach(row => {
    const select = row.querySelector('select');
    const inputs = row.querySelectorAll('input');
    const qty = parseFloat(inputs[0].value || 0);
    const cost = parseFloat(inputs[1].value || 0);
    const lineTotal = qty * cost;
    row.querySelector('.line-total').textContent = money(lineTotal);
    subTotal += lineTotal;
    tax += lineTotal * (getPurchaseTaxPercent(parseInt(select.value)) / 100);
  });
  const discount = parseFloat(document.getElementById('pDiscount').value || 0);
  document.getElementById('pSubtotal').textContent = money(subTotal);
  document.getElementById('pTax').textContent = money(tax);
  document.getElementById('pGrandTotal').textContent = money(subTotal + tax - discount);
}

async function savePurchase(e) {
  e.preventDefault();
  const items = [];
  document.querySelectorAll('#purchaseItemsBody tr').forEach(row => {
    const select = row.querySelector('select');
    const inputs = row.querySelectorAll('input');
    if (select.value) {
      items.push({
        productId: parseInt(select.value),
        qty: parseInt(inputs[0].value),
        unitCost: parseFloat(inputs[1].value)
      });
    }
  });

  if (items.length === 0) return toast('Add at least one line item', 'error');

  const supplierVal = document.getElementById('pSupplier').value;
  if (!supplierVal) return toast('Please select a supplier', 'error');

  const payload = {
    supplierId: parseInt(supplierVal),
    purchaseDate: document.getElementById('pDate').value,
    discount: parseFloat(document.getElementById('pDiscount').value || 0),
    notes: document.getElementById('pNotes').value,
    items
  };

  try {
    if (editingPurchaseId) {
      // Update existing purchase
      await API.put(`/purchases/${editingPurchaseId}`, payload);
      toast('Purchase updated successfully', 'success');
    } else {
      // Create new purchase
      await API.post('/purchases', payload);
      toast('Purchase saved — stock updated', 'success');
    }
    purchaseModal.hide();
    allProducts = await API.get('/products');
    await loadPurchases();
  } catch (err) {
    toastError(err);
  }
}

async function viewPurchase(id) {
  try {
    const p = await API.get(`/purchases/${id}`);

    // Build items table
    const itemsHtml = p.items.map(i => `
      <tr>
        <td>${i.product.name}</td>
        <td>${i.qty}</td>
        <td>${money(i.unitCost)}</td>
        <td>${money(i.lineTotal)}</td>
      </tr>
    `).join('');

    // Build modal body
    const body = `
      <div class="row mb-3">
        <div class="col-md-6">
          <p><strong>Purchase #:</strong> ${p.purchaseNo}</p>
          <p><strong>Supplier:</strong> ${p.supplier.name}</p>
        </div>
        <div class="col-md-6">
          <p><strong>Date:</strong> ${fmtDate(p.purchaseDate)}</p>
          <p><strong>Status:</strong> <span class="badge-soft ${p.paymentStatus === 0 ? 'ok' : 'warn'}">${['Paid','Partially Paid','Unpaid'][p.paymentStatus]}</span></p>
        </div>
      </div>

      <div class="mb-3">
        <h6>Items</h6>
        <table class="table-clean">
          <thead>
            <tr>
              <th>Product</th>
              <th>Qty</th>
              <th>Unit Cost</th>
              <th>Total</th>
            </tr>
          </thead>
          <tbody>
            ${itemsHtml}
          </tbody>
        </table>
      </div>

      <div class="row justify-content-end">
        <div class="col-md-4">
          <div class="d-flex justify-content-between mb-1"><span>Subtotal</span><b>${money(p.subTotal)}</b></div>
          <div class="d-flex justify-content-between mb-2"><span>Tax</span><b>${money(p.taxAmount)}</b></div>
          <div class="d-flex justify-content-between mb-2"><span>Discount</span><b>${money(p.discount)}</b></div>
          <hr>
          <div class="d-flex justify-content-between fs-5"><span><strong>Total</strong></span><b>${money(p.totalAmount)}</b></div>
        </div>
      </div>
      ${p.notes ? `<p class="mt-3"><strong>Notes:</strong> ${p.notes}</p>` : ''}
    `;

    document.getElementById('viewPurchaseTitle').textContent = `Purchase ${p.purchaseNo}`;
    document.getElementById('viewPurchaseBody').innerHTML = body;
    viewPurchaseModal.show();
  } catch (err) {
    toastError(err);
  }
}
