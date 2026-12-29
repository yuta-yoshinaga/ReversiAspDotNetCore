////////////////////////////////////////////////////////////////////////////////
///	@file			FuncsJson.cs
///	@brief			ファンクションJSONクラス実装ファイル
///	@author			Yuta Yoshinaga
///	@date			2020.07.27
///	$Version:		$
///	$Revision:		$
///
/// Copyright (c) 2020 Yuta Yoshinaga.
///
/// Released under the MIT License. See the LICENSE file for details.
////////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		FuncsJson
	///	@brief		ファンクションJSONクラス実装ファイル
	///
	////////////////////////////////////////////////////////////////////////////////
	public class FuncsJson
	{
		#region メンバ変数
		private string _func;                       //!< ファンクション
		private string _param1;                     //!< パラメーター1
		private string _param2;                     //!< パラメーター2
		private string _param3;                     //!< パラメーター3
		private string _param4;                     //!< パラメーター4
		private string _param5;                     //!< パラメーター5
		#endregion

		#region プロパティ
		///	@brief	クライアントで実行する関数名
		public string func
		{
			get { return _func; }
			set { _func = value; }
		}
		///	@brief	関数に渡す 1 番目の値
		public string param1
		{
			get { return _param1; }
			set { _param1 = value; }
		}
		///	@brief	関数に渡す 2 番目の値
		public string param2
		{
			get { return _param2; }
			set { _param2 = value; }
		}
		///	@brief	関数に渡す 3 番目の値
		public string param3
		{
			get { return _param3; }
			set { _param3 = value; }
		}
		///	@brief	関数に渡す 4 番目の値
		public string param4
		{
			get { return _param4; }
			set { _param4 = value; }
		}
		///	@brief	関数に渡す 5 番目の値
		public string param5
		{
			get { return _param5; }
			set { _param5 = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				FuncsJson()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public FuncsJson()
		{
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				FuncsJson Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public FuncsJson Clone()
		{
			return (FuncsJson)MemberwiseClone();
		}
	}
}
