import axios from 'axios'
import { BASE_URL_ACCOUNT } from '../constants'
import { toHttpError } from '../../../lib/http/httpError'

const instance = axios.create({
  baseURL: BASE_URL_ACCOUNT,
  withCredentials: true,
})

instance.interceptors.request.use(
  (config) => {
    return config
  },
  (error) => {
    return Promise.reject(error)
  },
)

instance.interceptors.response.use(
  (response) => {
    return response
  },
  async (error) => {
    // 401 giữ nguyên AxiosError: interceptor refresh token của host cần `error.config` / `error.response`.
    if (error?.response?.status === 401) {
      return Promise.reject(error)
    }
    return Promise.reject(await toHttpError(error))
  },
)

export default instance
