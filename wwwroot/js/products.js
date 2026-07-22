let categories = [];
let productModal, stockModal;

document.addEventListener('DOMContentLoaded', async () => {
  productModal = new bootstrap.Modal(document.getElementById('productModal'));
  stockModal = new bootstrap.Modal(document.getElementById('stockModal'));

  await loadCategories();

  const params = new URLSearchParams(location.search);
  if (params.get('lowStock') === '1') document.getElementById('lowStockOnly').checked = true;

  await loadProducts();

  document.getElementById('productForm').addEventListener('submit', saveProduct);
  document.getElementById('stockForm').addEventListener('submit', saveStockAdjustment);
});

async function loadCategories() {
  categories = await API.get('/categories');
  const sel = document.getElementById('fCategory');
  sel.innerHTML = categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
  const filterSel = document.getElementById('categoryFilter');
  filterSel.innerHTML = '<option value="">All categories</option>' +
    categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
}

async function loadProducts() {
  try {
    const search = document.getElementById('searchInput').value;
    const categoryId = document.getElementById('categoryFilter').value;
    const lowStockOnly = document.getElementById('lowStockOnly').checked;

    const qs = new URLSearchParams();
    if (search) qs.set('search', search);
    if (categoryId) qs.set('categoryId', categoryId);
    if (lowStockOnly) qs.set('lowStockOnly', 'true');

    const products = await API.get('/products?' + qs.toString());
    const body = document.getElementById('productsBody');
    body.innerHTML = '';

    document.getElementById('productsEmpty').style.display = products.length === 0 ? 'block' : 'none';

    // also fill the stock-adjust product dropdown
    const sSel = document.getElementById('sProduct');
    sSel.innerHTML = products.map(p => `<option value="${p.id}">${p.name} (${p.sku}) — ${p.stockQty} in stock</option>`).join('');

    products.forEach(p => {
      const statusBadge = !p.isActive
        ? '<span class="badge-soft muted">Inactive</span>'
        : p.isLowStock
          ? '<span class="badge-soft warn">Low Stock</span>'
          : '<span class="badge-soft ok">In Stock</span>';

      body.innerHTML += `
        <tr>
          <td><code>${p.sku}</code></td>
          <td><b>${p.name}</b><div class="text-muted-custom" style="font-size:.78rem">${p.brand || ''} ${p.modelNo || ''}</div></td>
          <td>${p.categoryName}</td>
          <td>${money(p.purchasePrice)}</td>
          <td>${money(p.salePrice)}</td>
          <td>${p.stockQty}</td>
          <td>${statusBadge}</td>
          <td class="text-end">
            <button class="btn btn-sm btn-outline-accent" onclick="openEditModal(${p.id})">Edit</button>
          </td>
        </tr>`;
    });
  } catch (err) {
    toastError(err);
  }
}

function openCreateModal() {
  document.getElementById('productForm').reset();
  document.getElementById('productId').value = '';
  document.getElementById('productModalTitle').textContent = 'Add Product';
  document.getElementById('openingStockWrap').style.display = 'block';
  document.getElementById('fTax').value = 18;
  document.getElementById('fReorder').value = 5;
}

async function openEditModal(id) {
  try {
    const p = await API.get(`/products/${id}`);
    document.getElementById('productModalTitle').textContent = 'Edit Product';
    document.getElementById('productId').value = p.id;
    document.getElementById('fName').value = p.name;
    document.getElementById('fBrand').value = p.brand || '';
    document.getElementById('fModelNo').value = p.modelNo || '';
    document.getElementById('fSku').value = p.sku;
    document.getElementById('fCategory').value = p.categoryId;
    document.getElementById('fPurchasePrice').value = p.purchasePrice;
    document.getElementById('fSalePrice').value = p.salePrice;
    document.getElementById('fTax').value = p.taxPercent;
    document.getElementById('fReorder').value = p.reorderLevel;
    document.getElementById('fDescription').value = p.description || '';
    // stock is not editable directly on edit - only via Adjust Stock
    document.getElementById('openingStockWrap').style.display = 'none';
    productModal.show();
  } catch (err) {
    toastError(err);
  }
}

async function saveProduct(e) {
  e.preventDefault();
  const id = document.getElementById('productId').value;
  const payload = {
    name: document.getElementById('fName').value,
    brand: document.getElementById('fBrand').value,
    modelNo: document.getElementById('fModelNo').value,
    sku: document.getElementById('fSku').value,
    serialNumber: document.getElementById('fSerial').value,
    categoryId: parseInt(document.getElementById('fCategory').value),
    purchasePrice: parseFloat(document.getElementById('fPurchasePrice').value),
    salePrice: parseFloat(document.getElementById('fSalePrice').value),
    taxPercent: parseFloat(document.getElementById('fTax').value || 0),
    reorderLevel: parseInt(document.getElementById('fReorder').value || 0),
    stockQty: parseInt(document.getElementById('fOpeningStock').value || 0),
    description: document.getElementById('fDescription').value,
    isActive: true
  };

  try {
    if (id) {
      await API.put(`/products/${id}`, payload);
      toast('Product updated', 'success');
    } else {
      await API.post('/products', payload);
      toast('Product created', 'success');
    }
    productModal.hide();
    await loadProducts();
  } catch (err) {
    toastError(err);
  }
}

function openStockModal() {
  document.getElementById('stockForm').reset();
}

async function saveStockAdjustment(e) {
  e.preventDefault();
  const payload = {
    productId: parseInt(document.getElementById('sProduct').value),
    direction: document.getElementById('sDirection').value,
    qty: parseInt(document.getElementById('sQty').value),
    notes: document.getElementById('sNotes').value
  };
  try {
    await API.post('/products/adjust-stock', payload);
    toast('Stock adjusted', 'success');
    stockModal.hide();
    await loadProducts();
  } catch (err) {
    toastError(err);
  }
}
