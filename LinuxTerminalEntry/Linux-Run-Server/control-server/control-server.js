const path = require('path')
const childProcess = require('child_process')
const moment = require('moment')
const fs = require('fs')
const archiver = require('archiver')
const extractZip = require('extract-zip')
const express = require('express')

const DEV_MODE = false

class WorldServer{
	#absolutePath

	get absolutePath(){
		return this.#absolutePath
	}

	constructor(absolutePath){
		this.#absolutePath = absolutePath
	}

	#process = null

	get isStopped(){
		return this.#process === null
	}

	static #EXECUTABLE_RELATIVE_PATH = 'TerminalEntry.exe'
	static #EXECUTABLE_RUNTIME_COMMAND = 'mono'

	#dailyRestartTimeoutId

	async start(){
		let result = false
		if(this.#process === null){
			const executableAbsolutePath = path.posix.join(this.#absolutePath, WorldServer.#EXECUTABLE_RELATIVE_PATH)
			const spawnedProcess = process.platform === 'win32'
				? childProcess.spawn(executableAbsolutePath, [], {
					cwd: this.#absolutePath,
					detached: true,
					stdio: 'ignore',
					windowsHide: true
				})
				: childProcess.spawn(WorldServer.#EXECUTABLE_RUNTIME_COMMAND, [executableAbsolutePath], {
					cwd: this.#absolutePath,
					detached: true,
					stdio: 'ignore'
				})
			await new Promise((resolve, reject) => {
				spawnedProcess.on('spawn', resolve)
				spawnedProcess.on('error', reject)
			})
			spawnedProcess.on('exit', () => this.#process = null)
			this.#process = spawnedProcess
			this.#dailyRestartTimeoutId = setTimeout(
				async () => {
					try{
						if(await this.stop() === true){
							await this.createBackup()
							await this.start()
						}
						
					}
					catch(_){}
				},
				moment().utc().endOf('day') - moment()
			)
			result = true
		}
		return result
	}

	static #KILL_SIGNAL = 'SIGINT'

	async stop(){
		clearTimeout(this.#dailyRestartTimeoutId)
		let result = false
		if(this.#process !== null){
			this.#process.kill(WorldServer.#KILL_SIGNAL)
			await new Promise((resolve, reject) => {
				this.#process.on('exit', resolve)
				this.#process.on('error', reject)
			})
			result = true
		}
		return result
	}

	static MOMENT_FORMAT = 'YYYY-MM-DDTHH-mm-ssZZ'
	static MOMENT_FORMAT_REGEX_PATTERN = '\\d\\d\\d\\d-\\d\\d-\\d\\dT\\d\\d-\\d\\d-\\d\\d[-+]\\d\\d\\d\\d'
	static BACKUP_FORMAT = 'zip'
	static #BACKUP_COMPRESSION_LEVEL = 9
	static #BACKUPS_DIRECTORY_RELATIVE_PATH = 'WorldBackups'
	static BACKUP_FILENAME_FIELD = 'filename'
	static BACKUP_BYTES_FIELD = 'bytes'

	async backupsList(){
		const
			backupsDirectoryAbsolutePath = path.posix.join(this.#absolutePath, WorldServer.#BACKUPS_DIRECTORY_RELATIVE_PATH),
			archivesFilenames = await fs.promises.readdir(backupsDirectoryAbsolutePath)
		return Promise.all(archivesFilenames.map(
			archiveFilename => new Promise(
				resolve => fs
					.promises
					.stat(path.posix.join(backupsDirectoryAbsolutePath, archiveFilename))
					.then(
						archiveStatistics => resolve({
							[WorldServer.BACKUP_FILENAME_FIELD]: archiveFilename,
							[WorldServer.BACKUP_BYTES_FIELD]: archiveStatistics.size
						})
					)
			)
		))
	}

	static #WORLD_DIRECTORY_RELATIVE_PATH = 'Worlds/World'
	static #BACKUP_INTERNAL_PATHS_BLACKLIST = new Set(['Project.bak'])

	archiveFilename(){
		return path.posix.basename(this.#absolutePath) + '-' + moment().format(WorldServer.MOMENT_FORMAT) + '.' + WorldServer.BACKUP_FORMAT
	}

	archiveAbsolutePath(archiveFilename){
		return path.posix.join(this.#absolutePath, WorldServer.#BACKUPS_DIRECTORY_RELATIVE_PATH, archiveFilename)
	}

	async createBackup(){
		let result = null
		if(this.#process === null){
			result = await new Promise((resolve, reject) => {
				const
					worldArchiver = archiver(WorldServer.BACKUP_FORMAT, {
						zlib: {level: WorldServer.#BACKUP_COMPRESSION_LEVEL}
					}),
					archiveFilename = this.archiveFilename()
				worldArchiver.pipe(fs.createWriteStream(this.archiveAbsolutePath(archiveFilename)))
				worldArchiver
					.on('error', error => reject(error))
					.directory(
						path.posix.join(this.#absolutePath, WorldServer.#WORLD_DIRECTORY_RELATIVE_PATH),
						false,
						entry => WorldServer.#BACKUP_INTERNAL_PATHS_BLACKLIST.has(entry.name) ? false : entry
					)
					.finalize()
					.then(() => resolve({
						[WorldServer.BACKUP_FILENAME_FIELD]: archiveFilename,
						[WorldServer.BACKUP_BYTES_FIELD]: worldArchiver.pointer()
					}))
			})
		}
		return result
	}

	async restoreFromBackup(archiveFilename){
		let result = false
		if(this.#process === null){
			const worldDirectoryAbsolutePath = path.posix.join(this.#absolutePath, WorldServer.#WORLD_DIRECTORY_RELATIVE_PATH)
			await fs.promises.rm(worldDirectoryAbsolutePath, {
				recursive: true,
				force: true
			})
			await extractZip(
				path.posix.join(this.#absolutePath, WorldServer.#BACKUPS_DIRECTORY_RELATIVE_PATH, archiveFilename), {
					dir: worldDirectoryAbsolutePath,
					defaultDirMode: 0o777,
					defaultFileMode: 0o666
				}
			)
			result = true
		}
		return result
	}

	static #LOG_FILE_RELATIVE_PATH = 'Bugs/Game.log'
	static LINE_DELIMITERS_REGEX = /[\r\n]+/
	static #LOG_INFO_REGEX = /^\d\d:\d\d:\d\d\.\d\d\d INFO: /
	static #LOG_START = 'Survivalcraft starting up at'
	static #LOG_INFO_START_INDEX = 19
	static #logStartDate(logLine){
		return +moment(logLine.slice(48, 67) + logLine.slice(9, 12), 'MM/DD/YYYY HH:mm:ss.SSS')
	}
	static #DAY = 1000 * 60 * 60 * 24
	static #logInfoTime(logLine){
		return +moment(logLine.slice(0, 12), 'HH:mm:ss.SSS') % WorldServer.#DAY
	}
	static #LOG_IN_POSITION_REGEX = /(.+) in position (-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)/g
	static #LOG_TELEPORTED_TO_REGEX = /Teleported (.+) to (-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)/g
	static #POSITIONS_HISTORY_DATE_FIELD = 'date'
	static #POSITIONS_HISTORY_TYPE_FIELD = 'type'
	static #POSITIONS_HISTORY_TELEPORTED_TO = 'to'
	static #POSITIONS_HISTORY_IN_POSITION = 'in'
	static #POSITIONS_HISTORY_PLAYER_NAME_FIELD = 'playerName'
	static #POSITIONS_HISTORY_COORDINATES_FIELD = 'coordinates'

	async getPositionsHistory(startDate, endDate){
		const
			logFile = await fs.promises.readFile(path.posix.join(this.#absolutePath, WorldServer.#LOG_FILE_RELATIVE_PATH)),
			logLines = logFile.toString().split(WorldServer.LINE_DELIMITERS_REGEX),
			positionsHistory = []
		let date = 0
		for(let c = 0; c < logLines.length; c++){
			const line = logLines[c]
			if(WorldServer.#LOG_INFO_REGEX.test(line)){
				if(line.startsWith(WorldServer.#LOG_START, WorldServer.#LOG_INFO_START_INDEX))
					date = WorldServer.#logStartDate(line)
				else if(date !== 0){
					const
						dateTime = date % WorldServer.#DAY,
						time = WorldServer.#logInfoTime(line)
					date += time - dateTime
					if(time < dateTime)
						date += WorldServer.#DAY
					if(date > endDate)
						break
					if(date >= startDate){
						const
							subline = line.slice(WorldServer.#LOG_INFO_START_INDEX),
							inPosition = [...subline.matchAll(WorldServer.#LOG_IN_POSITION_REGEX)][0]?.slice(1),
							teleportedTo = [...subline.matchAll(WorldServer.#LOG_TELEPORTED_TO_REGEX)][0]?.slice(1)
						if(inPosition !== undefined || teleportedTo !== undefined)
							positionsHistory.push({
								[WorldServer.#POSITIONS_HISTORY_DATE_FIELD]: date,
								[WorldServer.#POSITIONS_HISTORY_TYPE_FIELD]: inPosition === undefined
									? WorldServer.#POSITIONS_HISTORY_TELEPORTED_TO
									: WorldServer.#POSITIONS_HISTORY_IN_POSITION,
								[WorldServer.#POSITIONS_HISTORY_PLAYER_NAME_FIELD]: (inPosition ?? teleportedTo)[0],
								[WorldServer.#POSITIONS_HISTORY_COORDINATES_FIELD]: (inPosition ?? teleportedTo).slice(1).map(Math.round)
							})
					}
				}
			}
		}
		return positionsHistory
	}
}

(async () => {
	const
		LOG_CSV_HEADERS = [
			'Date',
			'User',
			'Method',
			'Resource',
			'Latency',
			'Code',
			'Status'
		],

		WORLD_SERVERS_DIRECTORY_RELATIVE_PATH = '../world-servers',

		SETTINS_FILENAME = 'control-server.json',

		SETTINGS_ACCOUNT_CREDENTIALS = 'accountCredentials',
		SETTINGS_SUPER_ACCOUNTS = 'superAccounts',

		HTTP_AUTH_HEADER = 'WWW-Authenticate',
		HTTP_AUTH_BASIC = 'Basic',
		HTTP_AUTH_DELIMITER = ' ',
		HTTP_AUTH_ACCOUNT_CREDENTIALS_DELIMITER = ':',

		HTTP_STATUS_UNAUTHORIZED = 401,
		HTTP_STATUS_METHOD_NOT_ALLOWED = 405,
		HTTP_STATUS_NOT_FOUND = 404,
		HTTP_STATUS_BAD_REQUEST = 400,
		HTTP_STATUS_INTERNAL_SERVER_ERROR = 500,
		HTTP_STATUS_OK = 200,
		HTTP_STATUS_CREATED = 201,
		HTTP_STATUS_NO_CONTENT = 204,

		HTTP_METHOD_OPTIONS = 'OPTIONS',
		HTTP_METHOD_GET = 'GET',
		HTTP_METHOD_POST = 'POST',
		HTTP_METHOD_DELETE = 'DELETE',

		URL_API = '/api',

		URL_WORLD_SERVER_PARAM = 'worldServer',
		URL_ARCHIVE_FILENAME_PARAM = 'archiveFilename',

		URL_FILENAME_QUERY_PARAM = 'filename',
		URL_START_DATE_QUERY_PARAM = 'startDate',
		URL_END_DATE_QUERY_PARAM = 'endDate',

		URL_IS_SUPER = URL_API + '/isSuper',
		URL_WORLD_SERVERS = URL_API + '/worldServers',
		URL_IS_STOPPED = URL_API + '/isStopped/:' + URL_WORLD_SERVER_PARAM,
		URL_START = URL_API + '/start/:' + URL_WORLD_SERVER_PARAM,
		URL_STOP = URL_API + '/stop/:' + URL_WORLD_SERVER_PARAM,
		URL_SETTINGS_XML = URL_API + '/settingsXml/:' + URL_WORLD_SERVER_PARAM,
		URL_BACKUPS_LIST = URL_API + '/backupsList/:' + URL_WORLD_SERVER_PARAM,
		URL_BACKUP_ZIP = URL_API + '/backupZip/:' + URL_WORLD_SERVER_PARAM + '/:' + URL_ARCHIVE_FILENAME_PARAM + '?',
		URL_CREATE_BACKUP = URL_API + '/createBackup/:' + URL_WORLD_SERVER_PARAM,
		URL_RESTORE_FROM_BACKUP = URL_API + '/restoreFromBackup/:' + URL_WORLD_SERVER_PARAM,
		URL_DELETE_BACKUP = URL_API + '/deleteBackup/:' + URL_WORLD_SERVER_PARAM,
		URL_POSITIONS_HISTORY = URL_API + '/positionsHistory/:' + URL_WORLD_SERVER_PARAM,
		URL_API_REQUESTS_HISTORY = URL_API + '/requestsHistory/:' + URL_WORLD_SERVER_PARAM,

		SETTINGS_XML_FILENAME = 'Settings.xml',

		LOG_FILENAME_REGEX = new RegExp('control-server-' + WorldServer.MOMENT_FORMAT_REGEX_PATTERN + '.csv'),

		CLIENT_DIRECTORY_NAME = 'control-client',

		TCP_PORT = 81,

		TERMINATION_SIGNALS = [
			'SIGINT',
			'SIGTERM',
			'SIGTSTP'
		]

	async function settings(){
		return JSON.parse(
			(await fs.promises.readFile(
				path.posix.join(__dirname, SETTINS_FILENAME)
			)).toString()
		)
	}

	async function accountCredentials(){
		return new Set((await settings())[SETTINGS_ACCOUNT_CREDENTIALS].map(
			account => HTTP_AUTH_BASIC + HTTP_AUTH_DELIMITER + btoa(account.join(HTTP_AUTH_ACCOUNT_CREDENTIALS_DELIMITER))
		))
	}

	async function superAccounts(){
		return new Set((await settings())[SETTINGS_SUPER_ACCOUNTS])
	}

	async function isSuperAccount(req){
		return (await superAccounts())
		.has(requestsInfo.get(req).username)
	}

	function extractLogin(authorization){
		const fragments = atob(
			authorization.slice(HTTP_AUTH_BASIC.length + HTTP_AUTH_DELIMITER.length)
		).split(HTTP_AUTH_ACCOUNT_CREDENTIALS_DELIMITER)
		if(fragments.length === 2 && fragments[0].length > 0)
			return fragments[0]
	}

	function logCsv(array){
		console.log(array.map(
			value => '"' + (value ?? '').toString().replaceAll('"', '""') + '"'
		).join(','))
	}

	logCsv(LOG_CSV_HEADERS)

	function parseCsv(line){
		const row = []
		let
			startQuote = false,
			endQuote = false;
		[...line].forEach(char => {
			if(char === '"'){
				if(startQuote === false){
					startQuote = true
					row.push([])
				}
				else{
					if(endQuote === false)
						endQuote = true
					else{
						endQuote = false
						row.at(-1).push('"')
					}
				}
			}
			else{
				if(startQuote && !endQuote)
					row.at(-1).push(char)
				else if(startQuote && endQuote){
					startQuote = false
					endQuote = false
				}
			}
		})
		return row.map(chars => chars.join(''))
	}

	function denyHttpMethod(response){
		try{
			if(!response.headersSent)
				response
					.status(HTTP_STATUS_METHOD_NOT_ALLOWED)
					.end()
		}
		catch(_){}
	}

	function rejectHttpRequest(response){
		try{
			if(!response.headersSent)
				response
					.status(HTTP_STATUS_BAD_REQUEST)
					.end()
		}
		catch(_){}
	}

	function throwHttpServerError(response, error){
		try{
			if(!response.headersSent)
				response
					.status(HTTP_STATUS_INTERNAL_SERVER_ERROR)
					.json(error)
		}
		catch(_){}
	}

	function endWithoutContent(response){
		try{
			if(!response.headersSent)
				response
					.status(HTTP_STATUS_NO_CONTENT)
					.end()
		}
		catch(_){}
	}

	function backupFilenameRegex(worldServer){
		return new RegExp(`^${worldServer}-${WorldServer.MOMENT_FORMAT_REGEX_PATTERN}\\.${WorldServer.BACKUP_FORMAT}$`)
	}

	async function terminate(){
		try{
			server.closeIdleConnections()
			server.closeAllConnections()
			await new Promise(resolve => server.close(resolve))
		}
		catch(_){}
		finally{
			await Promise.allSettled(worldServersDirectoriesNames.map(worldServerDirectoryName =>
				worldServersByDirectoryName
					.get(worldServerDirectoryName)
					.stop()
			))
		}
	}

	TERMINATION_SIGNALS.forEach(terminationSignal => process.on(terminationSignal, terminate))

	process.on('uncaughtExceptionMonitor', terminate)

	const
		worldServersDirectoryAbsolutePath = path.posix.resolve(__dirname, WORLD_SERVERS_DIRECTORY_RELATIVE_PATH),
		worldServersDirectoriesNames = await fs.promises.readdir(worldServersDirectoryAbsolutePath),
		worldServersByDirectoryName = new Map(worldServersDirectoriesNames.map(
			worldServerDirectoryName => [
				worldServerDirectoryName,
				new WorldServer(path.posix.join(worldServersDirectoryAbsolutePath, worldServerDirectoryName))
			]
		)),

		requestsInfo = new Map(),

		app = express()
			.disable('x-powered-by')
			.use(function(req, res, next){
				if(DEV_MODE && req.headers.origin){
					res
						.setHeader('Access-Control-Allow-Origin', req.headers.origin)
						.setHeader('Access-Control-Allow-Credentials', true)
				}
				if(req.method === HTTP_METHOD_OPTIONS){
					if(!res.headersSent)
						res
							.setHeader('Access-Control-Allow-Headers', 'content-type')
							.setHeader('Access-Control-Allow-Methods', HTTP_METHOD_DELETE)
							.status(HTTP_STATUS_OK)
							.end()
				}
				else{
					requestsInfo.set(req, {
						date: +new Date(),
						username: (() => {
							let result = ''
							try{
								result = extractLogin(req.headers.authorization)
							}
							catch(_){}
							finally{
								return result
							}
						})()
					})
					const originalEnd = res.end
					res.end = function(...args){
						res.end = originalEnd
						res.end(...args)
						const
							responseDate = +new Date(), {
								date: requestDate,
								username: requestUsername
							} = requestsInfo.get(req),
							logEntry = {
								requestDate: moment(requestDate).format(WorldServer.MOMENT_FORMAT),
								requestUsername,
								requestMethod: req.method,
								requestUrl: req.originalUrl,
								responseLatency: responseDate - requestDate,
								responseStatusCode: res.statusCode,
								responseStatusMessage: res.statusMessage
							}
						requestsInfo.delete(req)
						logCsv(Object.values(logEntry))
					}
					next()
				}
			})
			.use(async function(req, res, next){
				if((await accountCredentials()).has(req.headers.authorization))
					next()
				else if(!res.headersSent)
					res
						.set(HTTP_AUTH_HEADER, HTTP_AUTH_BASIC)
						.status(HTTP_STATUS_UNAUTHORIZED)
						.end()
				
			})
			.all(URL_IS_SUPER, async function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else
					try{
						if(!res.headersSent)
							res
								.status(HTTP_STATUS_OK)
								.json(await isSuperAccount(req))
					}
					catch(error){
						throwHttpServerError(res, error)
					}
			})
			.all(URL_API_REQUESTS_HISTORY, async function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else{
					const
						worldServer = req.params[URL_WORLD_SERVER_PARAM],
						startDate = +(req.query[URL_START_DATE_QUERY_PARAM] ?? 0),
						endDate = +(req.query[URL_END_DATE_QUERY_PARAM] ?? new Date())
					if(
						!await isSuperAccount(req) ||
						!worldServersByDirectoryName.has(worldServer) ||
						!Number.isSafeInteger(startDate) || startDate < 0 ||
						!Number.isSafeInteger(endDate) || endDate < 0
					)
						rejectHttpRequest(res)
					else
						try{
							const
								directoryContent = await fs.promises.readdir(__dirname, {withFileTypes: true}),
								logsFilenames = directoryContent
									.filter(entry => entry.isFile() && LOG_FILENAME_REGEX.test(entry.name))
									.map(entry => entry.name),
								logsFiles = await Promise.all(
									logsFilenames.map(logFilename => fs.promises.readFile(path.posix.join(__dirname, logFilename)))
								),
								logsLines = logsFiles
									.map(
										logFile => logFile.toString().split(WorldServer.LINE_DELIMITERS_REGEX).slice(1, -1)
									)
									.flat(),
								logsRows = logsLines.map(parseCsv),
								logsRecords = logsRows
									.map(logRow => ({
										[LOG_CSV_HEADERS[0]]: +moment(logRow[0], WorldServer.MOMENT_FORMAT),
										[LOG_CSV_HEADERS[1]]: logRow[1],
										[LOG_CSV_HEADERS[2]]: logRow[2],
										[LOG_CSV_HEADERS[3]]: logRow[3],
										[LOG_CSV_HEADERS[4]]: +logRow[4],
										[LOG_CSV_HEADERS[5]]: +logRow[5],
										[LOG_CSV_HEADERS[6]]: logRow[6],
									}))
									.filter(logRecord =>
										logRecord[LOG_CSV_HEADERS[0]] >= startDate &&
										logRecord[LOG_CSV_HEADERS[0]] <= endDate &&
										logRecord[LOG_CSV_HEADERS[2]] !== HTTP_METHOD_GET &&
										logRecord[LOG_CSV_HEADERS[3]].startsWith(URL_API) &&
										new RegExp('\\/' + worldServer + '(?:\\/.*)?$', 'gm').test(
											logRecord[LOG_CSV_HEADERS[3]].split('?')[0]
										) &&
										logRecord[LOG_CSV_HEADERS[5]] !== HTTP_STATUS_UNAUTHORIZED
									)
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_OK)
									.json(logsRecords)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_WORLD_SERVERS, function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else if(!res.headersSent)
					res
						.status(HTTP_STATUS_OK)
						.json(worldServersDirectoriesNames)
			})
			.all(URL_IS_STOPPED, function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else{
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else if(!res.headersSent)
						res
							.status(HTTP_STATUS_OK)
							.json(
								worldServersByDirectoryName
									.get(worldServer)
									.isStopped
							)
				}
			})
			.all(URL_START, async function(req, res){
				if(req.method !== HTTP_METHOD_POST)
					denyHttpMethod(res)
				else{
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_CREATED)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.start()
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_STOP, async function(req, res){
				if(req.method !== HTTP_METHOD_POST)
					denyHttpMethod(res)
				else{
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_CREATED)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.stop()
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_SETTINGS_XML, async function(req, res){
				if(req.method === HTTP_METHOD_GET || req.method === HTTP_METHOD_POST){
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else{
						const absolutePath = path.posix.join(
							worldServersByDirectoryName.get(worldServer).absolutePath, SETTINGS_XML_FILENAME
						)
						if(req.method === HTTP_METHOD_GET){
							try{
								await new Promise((resolve, reject) => {
									if(!res.headersSent)
										res
											.status(HTTP_STATUS_OK)
											.sendFile(absolutePath, error => error ? reject(error) : resolve)
								})
							}
							catch(error){
								throwHttpServerError(res, error)
							}
						}
						else{
							try{
								if(!res.headersSent)
									res
										.status(HTTP_STATUS_CREATED)
										.json(await new Promise((resolve, reject) => {
											const writeStream = req.pipe(fs.createWriteStream(absolutePath))
											writeStream.on('close', () => resolve(writeStream.bytesWritten))
											writeStream.on('error', reject)
										}))
							}
							catch(error){
								throwHttpServerError(res, error)
							}
						}
					}
				}
				else
					denyHttpMethod(res)
			})
			.all(URL_BACKUPS_LIST, async function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else{
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_OK)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.backupsList()
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_BACKUP_ZIP, async function(req, res){
				if(req.method === HTTP_METHOD_GET || req.method === HTTP_METHOD_POST){
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else{
						if(req.method === HTTP_METHOD_GET){
							try{
								const
									archiveFilename = req.params[URL_ARCHIVE_FILENAME_PARAM],
									backupsList = await worldServersByDirectoryName
										.get(worldServer)
										.backupsList()
								if(backupsList.findIndex(
									backup => backup[WorldServer.BACKUP_FILENAME_FIELD] === archiveFilename
								) === -1)
									rejectHttpRequest(res)
								else
									await new Promise((resolve, reject) => {
										if(!res.headersSent)
											res
												.status(HTTP_STATUS_OK)
												.sendFile(
													worldServersByDirectoryName
														.get(worldServer)
														.archiveAbsolutePath(archiveFilename),
													error => error ? reject(error) : resolve
												)
									})

							}
							catch(error){
								throwHttpServerError(res, error)
							}
						}
						else{
							try{
								const
									archiveFilename = worldServersByDirectoryName
										.get(worldServer)
										.archiveFilename(),
									absolutePath = worldServersByDirectoryName
										.get(worldServer)
										.archiveAbsolutePath(archiveFilename)
								if(!res.headersSent)
									res
										.status(HTTP_STATUS_CREATED)
										.json(await new Promise((resolve, reject) => {
											const writeStream = req.pipe(fs.createWriteStream(absolutePath))
											writeStream.on('close', () => resolve({
												[WorldServer.BACKUP_FILENAME_FIELD]: archiveFilename,
												[WorldServer.BACKUP_BYTES_FIELD]: writeStream.bytesWritten
											}))
											writeStream.on('error', async error => {
												await fs.promises.rm(absolutePath, {force: true})
												reject(error)
											})
										}))
							}
							catch(error){
								throwHttpServerError(res, error)
							}
						}
					}
				}
				else
					denyHttpMethod(res)
			})
			.all(URL_CREATE_BACKUP, async function(req, res){
				if(req.method !== HTTP_METHOD_POST)
					denyHttpMethod(res)
				else{
					const worldServer = req.params[URL_WORLD_SERVER_PARAM]
					if(!worldServersByDirectoryName.has(worldServer))
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_CREATED)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.createBackup()
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_RESTORE_FROM_BACKUP, async function(req, res){
				if(req.method !== HTTP_METHOD_POST)
					denyHttpMethod(res)
				else{
					const
						worldServer = req.params[URL_WORLD_SERVER_PARAM],
						filename = req.query[URL_FILENAME_QUERY_PARAM]
					if(
						!worldServersByDirectoryName.has(worldServer) ||
						typeof filename !== 'string' || !backupFilenameRegex(worldServer).test(filename)
					)
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_CREATED)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.restoreFromBackup(filename)
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_DELETE_BACKUP, async function(req, res){
				if(req.method !== HTTP_METHOD_DELETE)
					denyHttpMethod(res)
				else{
					const
						worldServer = req.params[URL_WORLD_SERVER_PARAM],
						filename = req.query[URL_FILENAME_QUERY_PARAM],
						superAccount = await isSuperAccount(req)
					if(
						!worldServersByDirectoryName.has(worldServer) ||
						typeof filename !== 'string' || !backupFilenameRegex(worldServer).test(filename) ||
						!superAccount
					)
						rejectHttpRequest(res)
					else
						try{
							await fs.promises.rm(
								worldServersByDirectoryName
									.get(worldServer)
									.archiveAbsolutePath(filename),
								{force: true}
							)
							endWithoutContent(res)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.all(URL_POSITIONS_HISTORY, async function(req, res){
				if(req.method !== HTTP_METHOD_GET)
					denyHttpMethod(res)
				else{
					const
						worldServer = req.params[URL_WORLD_SERVER_PARAM],
						startDate = +(req.query[URL_START_DATE_QUERY_PARAM] ?? 0),
						endDate = +(req.query[URL_END_DATE_QUERY_PARAM] ?? new Date())
					if(
						!worldServersByDirectoryName.has(worldServer) ||
						!Number.isSafeInteger(startDate) || startDate < 0 ||
						!Number.isSafeInteger(endDate) || endDate < 0
					)
						rejectHttpRequest(res)
					else
						try{
							if(!res.headersSent)
								res
									.status(HTTP_STATUS_OK)
									.json(
										await worldServersByDirectoryName
											.get(worldServer)
											.getPositionsHistory(startDate, endDate)
									)
						}
						catch(error){
							throwHttpServerError(res, error)
						}
				}
			})
			.use(URL_API, function(_req, res){
				if(!res.headersSent)
					res
						.status(HTTP_STATUS_NOT_FOUND)
						.end()
			})
			.use(
				express.static(path.posix.join(__dirname, CLIENT_DIRECTORY_NAME)),
				function(req, res){
					if(!res.headersSent)
						res
							.status(req.method === HTTP_METHOD_GET ? HTTP_STATUS_NOT_FOUND : HTTP_STATUS_METHOD_NOT_ALLOWED)
							.end()
				}
			)
			.use(function(err, _req, res, _next){
				if(!res.headersSent)
					throwHttpServerError(res, err)
			}),

		server = app.listen(TCP_PORT)
})()