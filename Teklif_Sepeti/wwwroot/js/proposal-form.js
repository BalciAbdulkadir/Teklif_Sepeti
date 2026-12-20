// Teklif formu: dinamik satırlar ve anlık toplam hesabı.
// Hesaplama sunucudaki ProposalCalculator ile birebir aynıdır (kaydedilen değerleri sunucu hesaplar):
// iskonto KDV matrahından düşülür, KDV iskontolu tutar üzerinden ve oran bazında yuvarlanarak hesaplanır.
(function () {
    'use strict';

    const round2 = (v) => Math.round((v + Number.EPSILON) * 100) / 100;
    const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });
    const fmt = (v) => money.format(v);
    const num = (input) => {
        if (!input) return 0;
        const v = parseFloat(String(input.value).replace(',', '.'));
        return isNaN(v) ? 0 : v;
    };

    function calculate(items, discountType, discountValue) {
        const subtotal = round2(items.reduce((s, i) => s + round2(i.quantity * i.unitPrice), 0));
        let discount = discountType === 0 ? round2(subtotal * discountValue / 100) : round2(discountValue);
        discount = Math.min(Math.max(discount, 0), subtotal);

        const byRate = new Map();
        items.forEach(i => byRate.set(i.vatRate, (byRate.get(i.vatRate) || 0) + round2(i.quantity * i.unitPrice)));

        let vat = 0;
        byRate.forEach((groupSubtotal, rate) => {
            const groupDiscount = subtotal === 0 ? 0 : discount * groupSubtotal / subtotal;
            const base = round2(groupSubtotal - groupDiscount);
            vat += round2(base * rate / 100);
        });
        vat = round2(vat);

        const net = round2(subtotal - discount);
        return { subtotal, discount, net, vat, grand: round2(net + vat) };
    }

    if (typeof document !== 'undefined') document.addEventListener('DOMContentLoaded', function () {
        const table = document.querySelector('#itemsTable');
        if (!table) return;
        const tableBody = table.querySelector('tbody');
        const discountTypeSelect = document.getElementById('discountType');
        const discountValueInput = document.getElementById('discountValue');

        function readItems() {
            return Array.from(tableBody.querySelectorAll('tr')).map(row => ({
                row,
                quantity: num(row.querySelector('input[name$=".Quantity"]')),
                unitPrice: num(row.querySelector('input[name$=".UnitPrice"]')),
                vatRate: num(row.querySelector('input[name$=".VATRate"]'))
            }));
        }

        function updateTotals() {
            const items = readItems();
            items.forEach(i => {
                const cell = i.row.querySelector('.row-total');
                if (cell) cell.textContent = fmt(round2(i.quantity * i.unitPrice));
            });

            const t = calculate(items, parseInt(discountTypeSelect.value, 10) || 0, num(discountValueInput));
            document.getElementById('summarySubtotal').textContent = fmt(t.subtotal);
            document.getElementById('summaryDiscountAmount').textContent = '-' + fmt(t.discount);
            document.getElementById('summaryNetTotal').textContent = fmt(t.net);
            document.getElementById('summaryVatTotal').textContent = fmt(t.vat);
            document.getElementById('summaryGrandTotal').textContent = fmt(t.grand);
        }

        // Model binding sıralı indeks ister (Items[0], Items[1]...). Satır silinince boşluk
        // kalırsa sonraki tüm kalemler kaybolurdu; bu yüzden her değişiklikte yeniden numaralandırıyoruz.
        function reindex() {
            tableBody.querySelectorAll('tr').forEach((row, index) => {
                row.querySelectorAll('input').forEach(input => {
                    input.name = input.name.replace(/Items\[\d+\]/, `Items[${index}]`);
                });
            });
        }

        function addRow() {
            const index = tableBody.querySelectorAll('tr').length;
            const row = tableBody.insertRow();
            row.innerHTML = `
                <td><input name="Proposal.Items[${index}].Name" class="form-control" placeholder="Ürün veya hizmet açıklaması" required maxlength="500" /></td>
                <td><input name="Proposal.Items[${index}].Quantity" type="number" step="0.01" min="0.01" value="1" class="form-control item-calc" required /></td>
                <td><input name="Proposal.Items[${index}].Unit" value="Adet" class="form-control" list="unitOptions" maxlength="20" /></td>
                <td><input name="Proposal.Items[${index}].UnitPrice" type="number" step="0.01" min="0.01" value="" class="form-control item-calc" required /></td>
                <td><input name="Proposal.Items[${index}].VATRate" type="number" step="1" min="0" max="100" value="20" class="form-control item-calc" list="vatOptions" required /></td>
                <td class="text-end row-total">0,00 ₺</td>
                <td><button type="button" class="btn btn-outline-danger btn-sm remove-row" title="Satırı sil">Sil</button></td>`;
            row.querySelector('input').focus();
            updateTotals();
        }

        document.getElementById('addRow').addEventListener('click', addRow);

        tableBody.addEventListener('click', function (event) {
            const button = event.target.closest('.remove-row');
            if (!button) return;
            button.closest('tr').remove();
            reindex();
            updateTotals();
        });

        tableBody.addEventListener('input', function (event) {
            if (event.target.classList.contains('item-calc')) updateTotals();
        });
        discountTypeSelect.addEventListener('change', updateTotals);
        discountValueInput.addEventListener('input', updateTotals);

        // Önceki müşterilerden otomatik tamamlama
        const customerInput = document.querySelector('[data-customers-url]');
        if (customerInput && window.fetch) {
            const list = document.getElementById('customerOptions');
            const emailInput = document.querySelector('input[name="Proposal.CustomerEmail"]');
            const addressInput = document.querySelector('textarea[name="Proposal.CustomerAddress"]');
            let customers = [];
            fetch(customerInput.dataset.customersUrl, { credentials: 'same-origin' })
                .then(r => r.ok ? r.json() : [])
                .then(data => {
                    customers = data;
                    data.forEach(c => {
                        const option = document.createElement('option');
                        option.value = c.name;
                        list.appendChild(option);
                    });
                })
                .catch(() => { });
            customerInput.addEventListener('change', function () {
                const match = customers.find(c => c.name.toLocaleLowerCase('tr-TR') === customerInput.value.trim().toLocaleLowerCase('tr-TR'));
                if (!match) return;
                if (emailInput && !emailInput.value && match.email) emailInput.value = match.email;
                if (addressInput && !addressInput.value && match.address) addressInput.value = match.address;
            });
        }

        if (tableBody.querySelectorAll('tr').length === 0) addRow();
        updateTotals();
    });

    // Node ile test edilebilsin diye dışa aç
    if (typeof module !== 'undefined') module.exports = { calculate };
})();
