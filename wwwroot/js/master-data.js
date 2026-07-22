let entityModal;
let currentTab = 'suppliers';

document.addEventListener('DOMContentLoaded', async () => {
  entityModal = new bootstrap.Modal(document.getElementById('entityModal'));
  document.getElementById('entityForm').addEventListener('submit', saveEntity);
  await Promise.all([loadSuppliers(), loadCustomers(), loadCategories()]);
});

function switchTab(tab) {
  currentTab = tab;
  ['suppliers', 'customers', 'categories'].forEach(t => {
    document.getElementById(`panel-${t}`).style.display = t === tab ? 'block' : 'none';
    document.getElementById(`tabBtn-${t}`).classList.toggle('active', t === tab);
  });
}

async function loadSuppliers() {
  const suppliers = await API.get('/suppliers');
  const body = document.getElementById('suppliersBody');
  body.innerHTML = suppliers.map(s => `
    <tr>
      <td><b>${s.name}</b></td>
      <td>${s.phone || '-'}</td>
      <td>${s.email || '-'}</td>
      <td>${s.isActive ? '<span class="badge-soft ok">Active</span>' : '<span class="badge-soft muted">Inactive</span>'}</td>
      <td class="text-end"><button class="btn btn-sm btn-outline-accent" onclick='editEntity("suppliers", ${JSON.stringify(s)})'>Edit</button></td>
    </tr>`).join('') || '<tr><td colspan="5" class="text-center text-muted-custom">No suppliers yet</td></tr>';
}

async function loadCustomers() {
  const customers = await API.get('/customers');
  const body = document.getElementById('customersBody');
  body.innerHTML = customers.map(c => `
    <tr>
      <td><b>${c.name}</b></td>
      <td>${c.phone || '-'}</td>
      <td>${c.email || '-'}</td>
      <td>${c.isActive ? '<span class="badge-soft ok">Active</span>' : '<span class="badge-soft muted">Inactive</span>'}</td>
      <td class="text-end"><button class="btn btn-sm btn-outline-accent" onclick='editEntity("customers", ${JSON.stringify(c)})'>Edit</button></td>
    </tr>`).join('') || '<tr><td colspan="5" class="text-center text-muted-custom">No customers yet</td></tr>';
}

async function loadCategories() {
  const categories = await API.get('/categories');
  const body = document.getElementById('categoriesBody');
  body.innerHTML = categories.map(c => `
    <tr>
      <td><b>${c.name}</b></td>
      <td>${c.description || '-'}</td>
      <td class="text-end"><button class="btn btn-sm btn-outline-accent" onclick='editEntity("categories", ${JSON.stringify(c)})'>Edit</button></td>
    </tr>`).join('') || '<tr><td colspan="3" class="text-center text-muted-custom">No categories yet</td></tr>';
}

function openEntityForm(tab) {
  currentTab = tab;
  document.getElementById('entityForm').reset();
  document.getElementById('entityId').value = '';
  document.getElementById('entityModalTitle').textContent = `Add ${tab.slice(0, -1)}`;
  toggleFieldsForTab(tab);
}

function editEntity(tab, entity) {
  currentTab = tab;
  document.getElementById('entityId').value = entity.id;
  document.getElementById('entityName').value = entity.name;
  document.getElementById('entityPhone').value = entity.phone || '';
  document.getElementById('entityEmail').value = entity.email || '';
  document.getElementById('entityAddress').value = entity.address || '';
  document.getElementById('entityDescription').value = entity.description || '';
  document.getElementById('entityModalTitle').textContent = `Edit ${tab.slice(0, -1)}`;
  toggleFieldsForTab(tab);
  entityModal.show();
}

function toggleFieldsForTab(tab) {
  const isCategory = tab === 'categories';
  document.querySelectorAll('.field-phone, .field-email, .field-address').forEach(el => el.style.display = isCategory ? 'none' : 'block');
  document.querySelector('.field-description').style.display = isCategory ? 'block' : 'none';
  entityModal.show();
}

async function saveEntity(e) {
  e.preventDefault();
  const id = document.getElementById('entityId').value;
  const isCategory = currentTab === 'categories';

  const payload = isCategory
    ? { name: document.getElementById('entityName').value, description: document.getElementById('entityDescription').value }
    : {
        name: document.getElementById('entityName').value,
        phone: document.getElementById('entityPhone').value,
        email: document.getElementById('entityEmail').value,
        address: document.getElementById('entityAddress').value,
        isActive: true
      };

  try {
    if (id) {
      await API.put(`/${currentTab}/${id}`, payload);
    } else {
      await API.post(`/${currentTab}`, payload);
    }
    toast('Saved successfully', 'success');
    entityModal.hide();
    if (currentTab === 'suppliers') await loadSuppliers();
    else if (currentTab === 'customers') await loadCustomers();
    else await loadCategories();
  } catch (err) {
    toastError(err);
  }
}
