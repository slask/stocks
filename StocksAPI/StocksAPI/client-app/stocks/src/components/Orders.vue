<script setup lang="ts">
  import { ref, onMounted, computed } from 'vue'
  import { useApi } from '../api'
  import * as XLSX from 'xlsx-js-style'
  import type ProductItem from '../models/ProductItem'
  import { ProductType, getProductTypeDisplayName } from '../models/ProductType'
  import type OrderItem from '../models/OrderItem'
  import type ShopOrder from '../models/ShopOrder'
  import OrdersList from './OrdersList.vue'
  import { useAuth0 } from '@auth0/auth0-vue'

  const { user } = useAuth0()

  const products = ref<ProductItem[]>([])
  const loading = ref(false)
  const search = ref('')
  const showProducts = ref(false)
  const orderItems = ref<OrderItem[]>([])
  // The shop orders the current order was generated from, remembered by the backend when it is finalized
  const shopOrders = ref<ShopOrder[]>([])
  const quantities = ref<Record<string, number>>({})
  const drawerOpen = ref(true)
  const clearOrderDialog = ref(false)
  const finalizeOrderDialog = ref(false)
  const finalizingOrder = ref(false)
  const clientName = ref('')
  const clientNameDialog = ref(false)
  const savingClientName = ref(false)
  const generatingOrder = ref(false)

  const shopOrderClientName = 'Multipli (din shop)'

  const { apiGet, apiPost } = useApi()

  // Client name validation rules
  const clientNameRules = [
    (v: string) => !!v || 'Client name is required',
    (v: string) => v.length <= 100 || 'Client name must be less than 100 characters',
  ]

  // Notification state
  const snackbar = ref(false)
  const snackbarText = ref('')
  const snackbarColor = ref('success')
  const snackbarTimeout = ref(4000)

  // Define table headers for products
  const headers = [
    {
      title: 'Product Name',
      key: 'productName',
      sortable: true,
    },
    {
      title: 'Category',
      key: 'category',
      sortable: true,
    },
    {
      title: 'Color',
      key: 'colorCode',
      sortable: true,
      width: '120px',
    },
    {
      title: 'Stock Count',
      key: 'stockCount',
      sortable: true,
      width: '130px',
    },
    {
      title: 'Quantity',
      key: 'quantity',
      sortable: false,
      width: '120px',
    },
    {
      title: 'Actions',
      key: 'actions',
      sortable: false,
      width: '100px',
    },
  ] as const

  // Define table headers for order items
  const orderHeaders = [
    {
      title: 'Product Name',
      key: 'productName',
      sortable: true,
    },
    {
      title: 'Category',
      key: 'category',
      sortable: true,
    },
    {
      title: 'Color',
      key: 'colorCode',
      sortable: true,
      width: '120px',
    },
    {
      title: 'Quantity',
      key: 'quantity',
      sortable: true,
      align: 'end',
      width: '100px',
    },
    {
      title: 'Actions',
      key: 'actions',
      sortable: false,
      width: '100px',
    },
  ] as const

  const totalItems = computed(() => {
    return orderItems.value.reduce((total, item) => total + item.quantity, 0)
  })

  const totalUniqueProducts = computed(() => {
    const uniqueProducts = new Set()
    orderItems.value.forEach(item => {
      uniqueProducts.add(item.productId + ';' + item.colorId)
    })
    return uniqueProducts.size
  })

  const getItemKey = (item: ProductItem) => {
    return `${item.productId}-${item.colorId}`
  }

  const fetchProducts = async () => {
    loading.value = true
    try {
      const response = await apiGet('/api/products')
      products.value = response.data.items as ProductItem[]
    } catch (error: any) {
      console.error('Error fetching products:', error)
      if (error.response?.status === 403) {
        showNotification('You do not have permission to view products.', 'error')
        return
      }
      showNotification('Failed to load products', 'error')
    } finally {
      loading.value = false
    }
  }

  const getStockStatus = (stockCount: number) => {
    if (stockCount === 0) return { color: '#EB0E0E', text: 'Out of Stock' }
    if (stockCount < 10) return { color: 'orange', text: 'Low Stock' }
    return { color: '#21603D', text: 'In Stock' }
  }

  const openOrder = async () => {
    clientNameDialog.value = true
  }

  const confirmClientName = async () => {
    if (!clientName.value || clientName.value.length > 100) {
      showNotification('Please enter a valid client name (max 100 characters)', 'error')
      return
    }

    savingClientName.value = true
    clientNameDialog.value = false
    showProducts.value = true

    await fetchProducts()
    loadOrderFromStorage()
    saveOrderToStorage() // Save client name immediately

    savingClientName.value = false
  }

  // Starts an order with the products of the new shop orders. The user still reviews and finalizes it.
  const generateFromShop = async () => {
    generatingOrder.value = true
    try {
      const response = await apiGet('/api/orders/shop-items')
      const items = response.data.items as OrderItem[]
      const shopOrderCount = response.data.shopOrderCount as number
      const alreadyFinalized = response.data.alreadyFinalizedOrderNumbers as string[]

      if (items.length === 0) {
        if (shopOrderCount > 0) {
          showNotification('None of the products in the new shop orders exist in stock', 'error')
        } else if (alreadyFinalized.length > 0) {
          showNotification(
            `Nothing to generate. All the orders still marked as new in Gomag were already finalized here: ${alreadyFinalized.join(', ')}`,
            'warning'
          )
        } else {
          showNotification('There are no new orders in the shop', 'error')
        }
        return
      }

      clientName.value = shopOrderClientName
      orderItems.value = items
      shopOrders.value = response.data.shopOrders
      saveOrderToStorage()
      drawerOpen.value = true
      showProducts.value = true

      await fetchProducts()
      notifyOrderGenerated(alreadyFinalized)
    } catch (error: any) {
      console.error('Error generating order from shop:', error)
      if (error.response?.status === 403) {
        showNotification('You do not have permission to generate orders.', 'error')
        return
      }
      showNotification('Failed to read the orders from the shop', 'error')
    } finally {
      generatingOrder.value = false
    }
  }

  const notifyOrderGenerated = (alreadyFinalized: string[]) => {
    const warnings: string[] = []

    if (alreadyFinalized.length > 0) {
      warnings.push(
        `This order contains only the products of the new shop orders. Gomag still has older orders marked as new that were already finalized here: ${alreadyFinalized.join(', ')}.`
      )
    }

    // Shop customers can order more than we have, which the quantity input does not allow, so point it out
    const stockCounts = new Map(products.value.map(product => [getItemKey(product), product.stockCount]))
    const overStock = orderItems.value.filter(
      item => item.quantity > (stockCounts.get(`${item.productId}-${item.colorId}`) ?? Infinity)
    )

    if (overStock.length > 0) {
      const names = overStock.map(item => `${item.productName} ${item.colorCode}`).join(', ')
      warnings.push(`These products exceed the available stock: ${names}.`)
    }

    if (warnings.length > 0) {
      showNotification(warnings.join(' '), 'warning')
      return
    }

    showNotification(`Order generated from ${shopOrders.value.length} shop orders`, 'success')
  }

  const addToOrder = (product: ProductItem) => {
    const itemKey = getItemKey(product)
    const quantity = quantities.value[itemKey] || 0

    if (quantity <= 0) {
      showNotification('Please enter a valid quantity', 'error')
      return
    }

    if (quantity > product.stockCount) {
      showNotification('Quantity cannot exceed available stock', 'error')
      return
    }

    // Check if item already exists in order
    const existingItemIndex = orderItems.value.findIndex(
      item => item.productId === product.productId && item.colorId === product.colorId
    )

    if (existingItemIndex >= 0) {
      // Update existing item
      orderItems.value[existingItemIndex].quantity += quantity
    } else {
      // Add new item
      orderItems.value.push({
        productId: product.productId,
        colorId: product.colorId,
        productName: product.productName,
        category: product.category,
        colorCode: product.colorCode,
        quantity: quantity,
      })
    }

    // Clear the quantity input
    quantities.value[itemKey] = 0

    // Save to localStorage
    saveOrderToStorage()

    showNotification(`Added ${quantity} items to order`, 'success')
  }

  const removeFromOrder = (orderItem: OrderItem) => {
    const index = orderItems.value.findIndex(
      item => item.productId === orderItem.productId && item.colorId === orderItem.colorId
    )

    if (index >= 0) {
      orderItems.value.splice(index, 1)
      // With nothing left of the generated order, its shop orders must not count as finalized
      if (orderItems.value.length === 0) shopOrders.value = []
      saveOrderToStorage()
      showNotification('Item removed from order', 'success')
    }
  }

  const saveOrderToStorage = () => {
    const orderData = {
      clientName: clientName.value,
      items: orderItems.value,
      shopOrders: shopOrders.value,
    }
    localStorage.setItem('currentOrder', JSON.stringify(orderData))
  }

  const loadOrderFromStorage = () => {
    const savedOrder = localStorage.getItem('currentOrder')
    if (savedOrder) {
      try {
        const orderData = JSON.parse(savedOrder)

        orderItems.value = orderData.items
        clientName.value = orderData.clientName || ''
        shopOrders.value = orderData.shopOrders || []
      } catch (error) {
        console.error('Error loading order from storage:', error)
        orderItems.value = []
        clientName.value = ''
        shopOrders.value = []
      }
    }
  }

  const openClearOrderDialog = () => {
    clearOrderDialog.value = true
  }

  const confirmClearOrder = () => {
    orderItems.value = []
    shopOrders.value = []
    clientName.value = ''
    localStorage.removeItem('currentOrder')
    clearOrderDialog.value = false
    showProducts.value = false
    showNotification('Order cleared', 'success')

    // Refresh the orders list when going back
    if (ordersListRef.value) {
      ordersListRef.value.refreshOrders()
    }
  }

  const closeClearOrderDialog = () => {
    clearOrderDialog.value = false
  }

  const showNotification = (message: string, color: 'success' | 'error' | 'warning') => {
    snackbarText.value = message
    snackbarColor.value = { success: '#21603D', error: '#EB0E0E', warning: 'warning' }[color]
    // Warnings are longer and need time to be read
    snackbarTimeout.value = color === 'warning' ? 15000 : 4000
    snackbar.value = true
  }

  const openFinalizeOrderDialog = () => {
    finalizeOrderDialog.value = true
  }

  const confirmFinalizeOrder = async () => {
    finalizingOrder.value = true

    try {
      const response = await apiPost('/api/orders', {
        clientName: clientName.value,
        items: orderItems.value,
        shopOrders: shopOrders.value,
      })
      console.log('Finalize Order response:', response.data)

      generateExcelFile()

      orderItems.value = []
      shopOrders.value = []
      clientName.value = ''
      localStorage.removeItem('currentOrder')
      finalizeOrderDialog.value = false
      showProducts.value = false

      showNotification('Order finalized successfully! Excel file downloaded.', 'success')

      // Refresh the orders list when going back
      if (ordersListRef.value) {
        ordersListRef.value.refreshOrders()
      }
    } catch (error: any) {
      console.error('Error finalizing order:', error)
      if (error.response?.status === 403) {
        showNotification('You do not have permission to finalize orders.', 'error')
        return
      }
      const errorMessage =
        error.response?.data?.errors?.generalErrors?.[0] ||
        error.response?.data?.message ||
        error.message ||
        'Failed to finalize order'
      showNotification(`Error: ${errorMessage}`, 'error')
    } finally {
      finalizingOrder.value = false
    }
  }

  const closeFinalizeOrderDialog = () => {
    finalizeOrderDialog.value = false
  }

  const generateExcelFile = () => {
    // Create workbook
    const workbook = XLSX.utils.book_new()

    // Order header information
    const headerData = [
      ['TTH Stocks - Order Report'],
      [''],
      ['Client Name:', clientName.value],
      ['Created By:', user.value?.username || user.value?.name || user.value?.email || 'Unknown User'],
      ['Order Date:', new Date().toLocaleDateString()],
      ['Total Items:', totalItems.value],
      ['Unique Products:', totalUniqueProducts.value],
      [''],
    ]

    // Group order items by product name and calculate subtotals
    const groupedItems = orderItems.value.reduce(
      (acc, item) => {
        if (!acc[item.productName]) {
          acc[item.productName] = []
        }
        acc[item.productName].push(item)
        return acc
      },
      {} as Record<string, OrderItem[]>
    )

    // Order items data with headers
    const itemsData = [['Product Name', 'Color Code', 'Quantity']]

    // Sort product names alphabetically and add grouped items with subtotals
    Object.keys(groupedItems)
      .sort((a, b) => a.localeCompare(b))
      .forEach(productName => {
        const items = groupedItems[productName]
        items.sort((a, b) => a.colorCode.localeCompare(b.colorCode))

        items.forEach(item => {
          itemsData.push([item.productName, item.colorCode, item.quantity.toString()])
        })

        const subtotal = items.reduce((sum, item) => sum + item.quantity, 0)
        itemsData.push([`Subtotal - ${productName}:`, '', subtotal.toString()])
        itemsData.push(['', '', ''])
      })

    if (itemsData[itemsData.length - 1][0] === '') {
      itemsData.pop()
    }

    itemsData.push([''], ['GRAND TOTAL:', '', totalItems.value.toString()])

    // Combine header and items data
    const allData = [...headerData, ...itemsData]

    // Create worksheet
    const worksheet = XLSX.utils.aoa_to_sheet(allData)

    // Set column widths
    worksheet['!cols'] = [
      { wch: 35 }, // Product Name
      { wch: 15 }, // Color Code
      { wch: 10 }, // Quantity
    ]

    // Define styles
    const titleStyle = {
      font: { bold: true, sz: 16, name: 'Arial' },
      alignment: { horizontal: 'center' },
    }

    const headerStyle = {
      font: { bold: true, sz: 12, name: 'Arial', color: { rgb: 'FFFFFF' } },
      fill: { fgColor: { rgb: '366092' } },
      border: {
        top: { style: 'thin', color: { rgb: '000000' } },
        bottom: { style: 'thin', color: { rgb: '000000' } },
        left: { style: 'thin', color: { rgb: '000000' } },
        right: { style: 'thin', color: { rgb: '000000' } },
      },
      alignment: { horizontal: 'center' },
    }

    const dataStyle = {
      font: { sz: 11, name: 'Arial' },
      border: {
        bottom: { style: 'thin', color: { rgb: '000000' } },
      },
    }

    const subtotalStyle = {
      font: { bold: true, sz: 11, name: 'Arial' },
      fill: { fgColor: { rgb: 'E8F4FD' } },
      border: {
        top: { style: 'thin', color: { rgb: '000000' } },
        bottom: { style: 'thin', color: { rgb: '000000' } },
        left: { style: 'thin', color: { rgb: '000000' } },
        right: { style: 'thin', color: { rgb: '000000' } },
      },
    }

    const grandTotalStyle = {
      font: { bold: true, sz: 12, name: 'Arial' },
      fill: { fgColor: { rgb: 'D4E6F1' } },
      border: {
        top: { style: 'medium', color: { rgb: '000000' } },
        bottom: { style: 'medium', color: { rgb: '000000' } },
        left: { style: 'medium', color: { rgb: '000000' } },
        right: { style: 'medium', color: { rgb: '000000' } },
      },
    }

    // Apply styles to cells
    const range = XLSX.utils.decode_range(worksheet['!ref'] || 'A1:C1')

    // Track which rows are subtotal and grand total rows
    const subtotalRows = new Set<number>()
    const grandTotalRows = new Set<number>()

    // First pass: identify special rows
    for (let row = range.s.r; row <= range.e.r; row++) {
      const cellA = worksheet[XLSX.utils.encode_cell({ r: row, c: 0 })]
      if (cellA && cellA.v) {
        const cellValue = cellA.v.toString()
        if (cellValue.startsWith('Subtotal -')) {
          subtotalRows.add(row)
        } else if (cellValue === 'GRAND TOTAL:') {
          grandTotalRows.add(row)
        }
      }
    }

    // Second pass: apply styles
    for (let row = range.s.r; row <= range.e.r; row++) {
      for (let col = range.s.c; col <= range.e.c; col++) {
        const cellAddress = XLSX.utils.encode_cell({ r: row, c: col })
        const cell = worksheet[cellAddress]

        if (!cell) continue

        // Title row (row 0)
        if (row === 0 && col === 0) {
          cell.s = titleStyle
        }
        // Header row (row 8)
        else if (row === 8) {
          cell.s = headerStyle
        }
        // Subtotal rows - apply to entire row
        else if (subtotalRows.has(row)) {
          cell.s = subtotalStyle
        }
        // Grand total rows - apply to entire row
        else if (grandTotalRows.has(row)) {
          cell.s = grandTotalStyle
        }
        // Regular data rows
        else if (row > 8 && cell.v !== undefined && cell.v !== '') {
          cell.s = dataStyle
        }
      }
    }

    // Merge title cell across all columns
    worksheet['!merges'] = [{ s: { r: 0, c: 0 }, e: { r: 0, c: 2 } }]

    // Add worksheet to workbook
    XLSX.utils.book_append_sheet(workbook, worksheet, 'Order')

    // Generate filename with client name and date
    const date = new Date().toISOString().split('T')[0]
    const sanitizedClientName = clientName.value.replace(/[^a-zA-Z0-9]/g, '_')
    const filename = `TTH_Order_${sanitizedClientName}_${date}.xlsx`

    // Download the file
    XLSX.writeFile(workbook, filename)
  }
  // Custom search function for multi-word search
  const customSearch = (value: any, query: string, item?: any) => {
    if (query == null || query === '') return true

    const searchTerms = query
      .toLowerCase()
      .split(' ')
      .filter(term => term.trim() !== '')
    const searchText =
      item?.columns.productName.toLowerCase() +
        ' ' +
        item?.columns.category.toLowerCase() +
        ' ' +
        item?.columns.colorCode?.toLowerCase() ||
      value.toString().toLowerCase() ||
      ''

    // Return true if every search term matches
    return searchTerms.every(term => searchText.includes(term))
  }

  onMounted(() => {
    loadOrderFromStorage()

    // If there's an existing order, show the products view
    if (clientName.value) {
      showProducts.value = true
      fetchProducts()
    }
  })

  // Add reference to OrdersList component
  const ordersListRef = ref<InstanceType<typeof OrdersList> | null>(null)

  // Add function to go back to orders list without clearing current order
  const backToOrdersList = () => {
    showProducts.value = false
    // Don't clear orderItems, clientName, or localStorage - keep the order in progress

    // Refresh the orders list
    if (ordersListRef.value) {
      ordersListRef.value.refreshOrders()
    }
  }

  // Add function to handle notifications from OrdersList component
  const handleNotification = (message: string, color: 'success' | 'error') => {
    showNotification(message, color)
  }
</script>

<template>
  <v-container>
    <v-row>
      <v-col cols="12">
        <v-card>
          <v-card-title class="d-flex align-center pe-2">
            <v-icon icon="mdi-clipboard-list" class="me-3"></v-icon>
            <div class="flex-grow-1">
              <span class="text-h5">Orders Management</span>
              <div v-if="showProducts && clientName" class="text-caption text-grey-darken-1">
                Client: {{ clientName }}
              </div>
            </div>
            <v-spacer></v-spacer>
            <!-- Show Back to Orders button when in products view -->
            <v-btn
              v-if="showProducts"
              color="grey-darken-1"
              prepend-icon="mdi-arrow-left"
              variant="outlined"
              @click="backToOrdersList"
              class="me-2"
            >
              Back to Orders
            </v-btn>

            <!-- Show Generate from shop button when in orders list view -->
            <v-btn
              v-if="!showProducts && !clientName"
              color="#021828"
              prepend-icon="mdi-cart-arrow-down"
              variant="outlined"
              @click="generateFromShop"
              :loading="generatingOrder"
              class="me-2"
            >
              Generate from shop
            </v-btn>

            <!-- Show Open Order button when in orders list view -->
            <v-btn
              v-if="!showProducts && !clientName"
              color="#021828"
              prepend-icon="mdi-plus"
              variant="elevated"
              @click="openOrder"
              :disabled="generatingOrder"
            >
              Open Order
            </v-btn>

            <!-- Show Continue Order button when there's an order in progress and in orders list view -->
            <v-btn
              v-if="!showProducts && clientName"
              color="#DCC0A1"
              prepend-icon="mdi-play"
              variant="elevated"
              @click="showProducts = true"
              class="ms-2"
            >
              Continue Order
            </v-btn>
          </v-card-title>

          <v-divider></v-divider>

          <!-- Order Summary Toggle Button -->
          <v-card-text v-if="showProducts && orderItems.length > 0" class="py-2">
            <v-row>
              <v-col cols="12" class="d-flex justify-end">
                <v-btn
                  :color="drawerOpen ? 'grey' : '#021828'"
                  :variant="drawerOpen ? 'outlined' : 'elevated'"
                  :prepend-icon="drawerOpen ? 'mdi-chevron-right' : 'mdi-chevron-left'"
                  @click="drawerOpen = !drawerOpen"
                >
                  {{ drawerOpen ? 'Hide' : 'Show' }} Order ({{ totalItems }} items, {{ totalUniqueProducts }} products)
                </v-btn>
              </v-col>
            </v-row>
          </v-card-text>

          <!-- Products Grid -->
          <v-card-text v-if="showProducts">
            <!-- Search field -->
            <v-row class="mb-4">
              <v-col cols="12" md="4">
                <v-text-field
                  v-model="search"
                  label="Search products..."
                  prepend-inner-icon="mdi-magnify"
                  variant="outlined"
                  clearable
                  density="compact"
                ></v-text-field>
              </v-col>
            </v-row>

            <!-- Products table -->
            <v-data-table
              v-model:search="search"
              :headers="headers"
              :items="products"
              :loading="loading"
              :custom-filter="customSearch"
              :filter-keys="['productName', 'category', 'colorCode']"
              class="elevation-2"
              loading-text="Loading products..."
              no-data-text="No products found"
              items-per-page="10"
              show-current-page
            >
              <!-- Category slot with display name -->
              <template v-slot:item.category="{ item }">
                {{ getProductTypeDisplayName(item.category as ProductType) }}
              </template>

              <!-- Color code slot with color chip -->
              <template v-slot:item.colorCode="{ item }">
                <v-chip color="#C6C6C6" size="small" variant="elevated" class="text-black">
                  {{ item.colorCode }}
                </v-chip>
              </template>

              <!-- Stock count slot with status indicator -->
              <template v-slot:item.stockCount="{ item }">
                <div class="d-flex align-center">
                  <v-chip
                    :color="getStockStatus(item.stockCount).color"
                    size="x-small"
                    :text="item.stockCount"
                    variant="elevated"
                  ></v-chip>
                </div>
              </template>

              <!-- Quantity input slot -->
              <template v-slot:item.quantity="{ item }">
                <v-number-input
                  v-model="quantities[getItemKey(item)]"
                  density="compact"
                  variant="outlined"
                  :min="0"
                  :max="item.stockCount"
                  :step="1"
                  style="width: 170px"
                ></v-number-input>
              </template>

              <!-- Actions slot -->
              <template v-slot:item.actions="{ item }">
                <v-btn
                  color="#1CB8E8"
                  size="small"
                  class="text-white"
                  variant="elevated"
                  @click="addToOrder(item)"
                  :disabled="!quantities[getItemKey(item)] || quantities[getItemKey(item)] <= 0"
                >
                  Add
                </v-btn>
              </template>

              <!-- Loading slot -->
              <template v-slot:loading>
                <v-skeleton-loader type="table-row@10"></v-skeleton-loader>
              </template>
            </v-data-table>
          </v-card-text>

          <!-- Orders List View - replaces the empty state -->
          <OrdersList v-if="!showProducts" ref="ordersListRef" @notification="handleNotification" />
        </v-card>
      </v-col>
    </v-row>

    <!-- Client Name Dialog -->
    <v-dialog v-model="clientNameDialog" max-width="500px" persistent>
      <v-card>
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-account" class="me-3"></v-icon>
          <span class="text-h5">Client Information</span>
        </v-card-title>

        <v-divider></v-divider>

        <v-card-text class="pt-6">
          <v-form @submit.prevent="confirmClientName">
            <v-text-field
              v-model="clientName"
              label="Client Name"
              placeholder="Enter client name"
              variant="outlined"
              :rules="clientNameRules"
              counter="100"
              maxlength="100"
              @keydown.enter="confirmClientName"
              required
              autofocus
            ></v-text-field>
          </v-form>
        </v-card-text>

        <v-card-actions class="px-6 pb-6">
          <v-spacer></v-spacer>
          <v-btn variant="outlined" @click="clientNameDialog = false" :disabled="savingClientName">Cancel</v-btn>
          <v-btn
            color="#021828"
            variant="elevated"
            @click="confirmClientName"
            :loading="savingClientName"
            :disabled="savingClientName || !clientName"
          >
            Start Order
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Clear Order Confirmation Dialog -->
    <v-dialog v-model="clearOrderDialog" max-width="500px" persistent>
      <v-card>
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-alert" class="me-3" color="error"></v-icon>
          <span class="text-h5">Clear Order</span>
        </v-card-title>

        <v-divider></v-divider>

        <v-card-text class="pt-6">
          <div class="text-body-1 mb-4">
            Are you sure you want to clear the entire order for
            <strong>{{ clientName }}</strong>
            ?
          </div>

          <div class="text-body-2 text-grey-darken-1 mb-4">
            This will remove all {{ totalItems }} items ({{ totalUniqueProducts }} products) from the order.
          </div>

          <v-alert type="warning" variant="tonal" class="mb-0">
            <strong>Warning:</strong>
            This action cannot be undone.
          </v-alert>
        </v-card-text>

        <v-card-actions class="px-6 pb-6">
          <v-spacer></v-spacer>
          <v-btn variant="outlined" @click="closeClearOrderDialog">Cancel</v-btn>
          <v-btn color="error" variant="elevated" @click="confirmClearOrder">Clear Order</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Finalize Order Confirmation Dialog -->
    <v-dialog v-model="finalizeOrderDialog" max-width="600px" persistent>
      <v-card>
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-check-circle" class="me-3" color="success"></v-icon>
          <span class="text-h5">Finalize Order</span>
        </v-card-title>

        <v-divider></v-divider>

        <v-card-text class="pt-6">
          <div class="text-body-1 mb-4">
            <strong>Please review your order carefully before finalizing:</strong>
          </div>

          <v-card variant="outlined" class="mb-4">
            <v-card-text>
              <div class="text-subtitle-1 mb-2">
                <strong>Client:</strong>
                {{ clientName }}
              </div>
              <div class="text-subtitle-1 mb-2">
                <strong>Total Items:</strong>
                {{ totalItems }}
              </div>
              <div class="text-subtitle-1">
                <strong>Unique Products:</strong>
                {{ totalUniqueProducts }}
              </div>
            </v-card-text>
          </v-card>

          <v-alert type="warning" variant="tonal" class="mb-4">
            <strong>Important:</strong>
            After submitting this order, the quantities will be automatically deducted from stock and this action cannot
            be undone.
          </v-alert>

          <div class="text-body-2 text-grey-darken-1">Are you sure you want to finalize this order?</div>
        </v-card-text>

        <v-card-actions class="px-6 pb-6">
          <v-spacer></v-spacer>
          <v-btn variant="outlined" @click="closeFinalizeOrderDialog" :disabled="finalizingOrder">Cancel</v-btn>
          <v-btn
            color="#021828"
            variant="elevated"
            class="text-white"
            @click="confirmFinalizeOrder"
            :loading="finalizingOrder"
            :disabled="finalizingOrder"
          >
            Finalize Order
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Order Items Drawer -->
    <v-navigation-drawer
      v-model="drawerOpen"
      location="right"
      temporary
      width="700"
      v-if="showProducts && orderItems.length > 0"
    >
      <v-card flat>
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-clipboard-list" class="me-3"></v-icon>
          <div class="flex-grow-1">
            <span class="text-h6">Current Order</span>
            <div class="text-caption text-grey-darken-1">Client: {{ clientName }}</div>
          </div>
          <div class="d-flex gap-2 me-3">
            <v-chip color="#021828" variant="elevated" class="text-white mr-2">{{ totalItems }} items</v-chip>
            <v-chip color="#DCC0A1" variant="elevated" class="text-black">{{ totalUniqueProducts }} products</v-chip>
          </div>
          <v-btn icon="mdi-chevron-right" variant="text" size="small" @click="drawerOpen = false"></v-btn>
        </v-card-title>

        <v-divider></v-divider>

        <v-card-text class="pa-0">
          <v-data-table
            :headers="orderHeaders"
            :items="orderItems"
            loading-text="Loading order items..."
            no-data-text="No items in order"
            items-per-page="10"
            density="compact"
          >
            <!-- Category slot with display name -->
            <template v-slot:item.category="{ item }">
              {{ getProductTypeDisplayName(item.category as ProductType) }}
            </template>

            <!-- Color code slot with color chip -->
            <template v-slot:item.colorCode="{ item }">
              <v-chip color="#C6C6C6" size="small" variant="elevated" class="text-black">
                {{ item.colorCode }}
              </v-chip>
            </template>

            <!-- Actions slot -->
            <template v-slot:item.actions="{ item }">
              <v-btn icon="mdi-delete" size="small" variant="text" color="error" @click="removeFromOrder(item)"></v-btn>
            </template>
          </v-data-table>
        </v-card-text>

        <v-divider></v-divider>

        <v-card-actions class="justify-center">
          <v-btn
            color="error"
            prepend-icon="mdi-delete"
            variant="outlined"
            @click="openClearOrderDialog"
            :disabled="orderItems.length === 0"
          >
            Clear Order
          </v-btn>
          <v-btn
            color="#021828"
            prepend-icon="mdi-check"
            variant="elevated"
            class="text-white me-2"
            @click="openFinalizeOrderDialog"
            :disabled="orderItems.length === 0"
          >
            Finalize Order
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-navigation-drawer>

    <!-- Notification Snackbar -->
    <v-snackbar v-model="snackbar" :color="snackbarColor" :timeout="snackbarTimeout" location="top right">
      {{ snackbarText }}
      <template v-slot:actions>
        <v-btn variant="text" @click="snackbar = false">Close</v-btn>
      </template>
    </v-snackbar>
  </v-container>
</template>

<style scoped></style>
