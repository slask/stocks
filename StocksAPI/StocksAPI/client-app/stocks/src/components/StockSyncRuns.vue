<script setup lang="ts">
  import { ref } from 'vue'
  import { useApi } from '../api'
  import type { StockSyncRun } from '../models/StockSyncRun'

  const runs = ref<StockSyncRun[]>([])
  const loading = ref(false)
  const totalRuns = ref(0)
  const itemsPerPage = ref(10)

  const detailsDialog = ref(false)
  const selectedRun = ref<StockSyncRun | null>(null)

  const { apiGet } = useApi()

  // Notification state
  const snackbar = ref(false)
  const snackbarText = ref('')

  const headers = [
    {
      title: 'Date',
      key: 'date',
      sortable: false,
      width: '200px',
    },
    {
      title: 'Status',
      key: 'status',
      sortable: false,
    },
    {
      title: 'Details',
      key: 'actions',
      sortable: false,
      width: '100px',
    },
  ] as const

  // The table calls this when it is first shown and whenever the page or page size changes
  const fetchRuns = async ({ page, itemsPerPage }: { page: number; itemsPerPage: number }) => {
    loading.value = true
    try {
      const response = await apiGet(`/api/stock-sync-runs?pageNumber=${page}&pageSize=${itemsPerPage}`)
      const data = response.data

      runs.value = data.items.map((run: any) => ({
        id: run.id,
        date: new Date(run.date),
        status: run.status,
      }))
      totalRuns.value = data.totalCount
    } catch (error: any) {
      console.error('Error fetching stock sync runs:', error)
      snackbarText.value =
        error.response?.status === 403
          ? 'You do not have permission to view the stock sync history.'
          : 'Failed to load the stock sync history'
      snackbar.value = true
    } finally {
      loading.value = false
    }
  }

  // The first line of the report is its summary
  const getSummary = (status: string) => status.split('\n')[0]

  const formatDate = (date: Date) => date.toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' })

  const openDetails = (run: StockSyncRun) => {
    selectedRun.value = run
    detailsDialog.value = true
  }
</script>

<template>
  <v-container>
    <v-row>
      <v-col cols="12">
        <v-card>
          <v-card-title class="d-flex align-center">
            <v-icon icon="mdi-sync" class="me-3"></v-icon>
            <span class="text-h5">Stock Sync History</span>
          </v-card-title>

          <v-divider></v-divider>

          <v-card-text>
            <v-data-table-server
              v-model:items-per-page="itemsPerPage"
              :headers="headers"
              :items="runs"
              :items-length="totalRuns"
              :loading="loading"
              class="elevation-1"
              loading-text="Loading stock sync history..."
              no-data-text="The stock sync has not run yet"
              show-current-page
              :items-per-page-options="[
                { value: 10, title: '10' },
                { value: 25, title: '25' },
                { value: 50, title: '50' },
                { value: 100, title: '100' },
              ]"
              @update:options="fetchRuns"
            >
              <template v-slot:item.date="{ item }">
                <span class="text-no-wrap">{{ formatDate(item.date) }}</span>
              </template>

              <template v-slot:item.status="{ item }">
                {{ getSummary(item.status) }}
              </template>

              <template v-slot:item.actions="{ item }">
                <v-btn
                  icon="mdi-eye"
                  size="small"
                  variant="text"
                  color="primary"
                  aria-label="View details"
                  @click="openDetails(item)"
                ></v-btn>
              </template>
            </v-data-table-server>
          </v-card-text>
        </v-card>
      </v-col>
    </v-row>

    <!-- Details Dialog -->
    <v-dialog v-model="detailsDialog" max-width="700px" scrollable>
      <v-card v-if="selectedRun">
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-sync" class="me-3"></v-icon>
          <span class="text-h6">Stock sync, {{ formatDate(selectedRun.date) }}</span>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" aria-label="Close" @click="detailsDialog = false"></v-btn>
        </v-card-title>

        <v-divider></v-divider>

        <v-card-text class="text-body-1 report">{{ selectedRun.status }}</v-card-text>

        <v-divider></v-divider>

        <v-card-actions>
          <v-spacer></v-spacer>
          <v-btn variant="outlined" @click="detailsDialog = false">Close</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Notification Snackbar -->
    <v-snackbar v-model="snackbar" color="#EB0E0E" timeout="4000" location="top right">
      {{ snackbarText }}
      <template v-slot:actions>
        <v-btn variant="text" @click="snackbar = false">Close</v-btn>
      </template>
    </v-snackbar>
  </v-container>
</template>

<style scoped>
  /* Keeps the line breaks of the report */
  .report {
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }
</style>
