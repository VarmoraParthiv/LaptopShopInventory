let products = [];
let cart = []; // { productId, name, sku, qty, unitPrice, taxPercent, availableStock }

document.addEventListener('DOMContentLoaded', async () => {
  document.getElementById('sDate').value = todayISO();
  await loadCustomers();
  await loadProducts();
  document.getElementById('productPicker').addEventListener('change', showStockHint);
  showStockHint();
});

async function loadCustomers() {
  const customers = await API.get('/customers?activeOnly=true');
  document.getElementById('sCustomer').innerHTML = customers.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
}

async function loadProducts() {
  products = await API.get('/products');
  document.getElementById('productPicker').innerHTML = products
    .map(p => `<option value="${p.id}">${p.name} (${p.sku}) — ${money(p.salePrice)}</option>`).join('');
  showStockHint();
}

function showStockHint() {
  const id = parseInt(document.getElementById('productPicker').value);
  const p = products.find(x => x.id === id);
  const hint = document.getElementById('stockHint');
  if (!p) { hint.textContent = ''; return; }
  hint.textContent = p.isLowStock
    ? `⚠ Only ${p.stockQty} left in stock (reorder level ${p.reorderLevel})`
    : `${p.stockQty} in stock`;
}

function addToCart() {
  const id = parseInt(document.getElementById('productPicker').value);
  const qty = parseInt(document.getElementById('pickQty').value || 0);
  const product = products.find(p => p.id === id);
  if (!product) return;
  if (qty <= 0) return toast('Enter a valid quantity', 'error');

  const existing = cart.find(c => c.productId === id);
  const alreadyInCart = existing ? existing.qty : 0;

  if (alreadyInCart + qty > product.stockQty) {
    return toast(`Only ${product.stockQty} units of ${product.name} available`, 'error');
  }

  if (existing) {
    existing.qty += qty;
  } else {
    cart.push({
      productId: product.id,
      name: product.name,
      sku: product.sku,
      qty,
      unitPrice: product.salePrice,
      taxPercent: product.taxPercent,
      availableStock: product.stockQty
    });
  }
  renderCart();
}

function removeFromCart(id) {
  cart = cart.filter(c => c.productId !== id);
  renderCart();
}

function updateCartQty(id, qty) {
  const item = cart.find(c => c.productId === id);
  if (!item) return;
  qty = parseInt(qty || 0);
  if (qty <= 0) return removeFromCart(id);
  if (qty > item.availableStock) {
    toast(`Only ${item.availableStock} units available`, 'error');
    qty = item.availableStock;
  }
  item.qty = qty;
  renderCart();
}

function renderCart() {
  const body = document.getElementById('cartBody');
  body.innerHTML = '';
  document.getElementById('cartEmpty').style.display = cart.length === 0 ? 'block' : 'none';

  let subTotal = 0, tax = 0;

  cart.forEach(item => {
    const lineTotal = item.qty * item.unitPrice;
    subTotal += lineTotal;
    tax += lineTotal * (item.taxPercent / 100);
    body.innerHTML += `
      <tr>
        <td><b>${item.name}</b><div class="text-muted-custom" style="font-size:.75rem">${item.sku}</div></td>
        <td><input type="number" min="1" value="${item.qty}" class="form-control form-control-sm" style="width:64px" onchange="updateCartQty(${item.productId}, this.value)"></td>
        <td>${money(lineTotal)}</td>
        <td><button class="btn btn-sm btn-outline-danger" onclick="removeFromCart(${item.productId})">✕</button></td>
      </tr>`;
  });

  const discount = parseFloat(document.getElementById('cDiscount').value || 0);
  document.getElementById('cSubtotal').textContent = money(subTotal);
  document.getElementById('cTax').textContent = money(tax);
  document.getElementById('cGrandTotal').textContent = money(subTotal + tax - discount);
}

async function checkout() {
  if (cart.length === 0) return toast('Cart is empty', 'error');

  const payload = {
    customerId: parseInt(document.getElementById('sCustomer').value),
    saleDate: document.getElementById('sDate').value,
    discount: parseFloat(document.getElementById('cDiscount').value || 0),
    paymentMethod: parseInt(document.getElementById('sPaymentMethod').value),
    items: cart.map(c => ({ productId: c.productId, qty: c.qty, unitPrice: c.unitPrice }))
  };

  const btn = document.getElementById('checkoutBtn');
  btn.disabled = true;
  btn.textContent = 'Processing…';

  try {
    const sale = await API.post('/sales', payload);
    toast(`Invoice ${sale.invoiceNo} created`, 'success');
    window.location.href = `invoice.html?id=${sale.id}`;
  } catch (err) {
    toastError(err);
    btn.disabled = false;
    btn.textContent = 'Complete Sale & Print Invoice';
  }
}
